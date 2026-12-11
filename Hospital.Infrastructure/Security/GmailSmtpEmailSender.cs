using System.Net.Mail;
using Hospital.Application.Abstractions.Services;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MimeKit;
using MailAddress = System.Net.Mail.MailAddress;
using SmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace Hospital.Infrastructure.Security;

public sealed record GmailSmtpEmailSettings(string Username, string AppPassword, string From, Uri PublicAppUrl)
{
    public static bool TryCreate(IConfiguration configuration, IHostEnvironment environment, out GmailSmtpEmailSettings? settings)
    {
        settings = null;
        if (!string.Equals(configuration["Email:Provider"], "GmailSmtp", StringComparison.OrdinalIgnoreCase)) return false;

        var username = configuration["Email:Gmail:Username"]?.Trim();
        var appPassword = configuration["Email:Gmail:AppPassword"];
        var from = configuration["Email:From"]?.Trim();
        var publicAppUrlText = configuration["Email:PublicAppUrl"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(appPassword) ||
            string.IsNullOrWhiteSpace(from) || from.Contains('\r') || from.Contains('\n') ||
            string.IsNullOrWhiteSpace(publicAppUrlText) ||
            !Uri.TryCreate(publicAppUrlText, UriKind.Absolute, out var publicAppUrl) ||
            (publicAppUrl.Scheme != Uri.UriSchemeHttps &&
             !(environment.IsDevelopment() && publicAppUrl.Scheme == Uri.UriSchemeHttp &&
               (publicAppUrl.IsLoopback || publicAppUrl.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)))) ||
            publicAppUrl.AbsolutePath != "/" || !string.IsNullOrEmpty(publicAppUrl.UserInfo) ||
            !string.IsNullOrEmpty(publicAppUrl.Query) || !string.IsNullOrEmpty(publicAppUrl.Fragment)) return false;

        try
        {
            var parsedFrom = new MailAddress(from);
            var normalizedPassword = new string(appPassword.Where(c => !char.IsWhiteSpace(c)).ToArray());
            if (!parsedFrom.Address.Equals(username, StringComparison.OrdinalIgnoreCase) || normalizedPassword.Length != 16 ||
                normalizedPassword.Any(c => !char.IsAsciiLetterOrDigit(c))) return false;

            settings = new GmailSmtpEmailSettings(username, normalizedPassword, from, publicAppUrl);
            return true;
        }
        catch (FormatException) { return false; }
    }
}

public sealed class GmailSmtpEmailSender(
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<GmailSmtpEmailSender> logger) : IEmailSender
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private const string SmtpHost = "smtp.gmail.com";
    private const int SmtpPort = 587;

    public async Task SendVerificationCodeAsync(string email, string code, string purpose, CancellationToken ct = default)
    {
        if (!GmailSmtpEmailSettings.TryCreate(configuration, environment, out var settings))
            throw new EmailProviderUnavailableException("Email delivery is not configured for Gmail SMTP.");
        if (code.Length != 6 || !code.All(char.IsAsciiDigit))
            throw new ArgumentException("Email security codes must contain exactly six digits.", nameof(code));

        using var smtp = new SmtpClient { Timeout = (int)Timeout.TotalMilliseconds };
        try
        {
            await smtp.ConnectAsync(SmtpHost, SmtpPort, SecureSocketOptions.StartTls, ct);
            await smtp.AuthenticateAsync(settings!.Username, settings.AppPassword, ct);
            var message = CreateMessage(settings, email, code, purpose);
            await MailKit.IMailTransportExtensions.SendAsync(smtp, message, ct);

            // SMTP provides no idempotency key. Once SendAsync begins, an interrupted response can
            // leave acceptance ambiguous, so never automatically retry and risk duplicating a code.
            try { await smtp.DisconnectAsync(true, CancellationToken.None); }
            catch (Exception ex)
            {
                logger.LogWarning("Gmail accepted a MediCore message, but SMTP disconnect failed ({ExceptionType}).", ex.GetType().Name);
            }

            logger.LogInformation("Gmail SMTP accepted a MediCore {Purpose} message.", PurposeName(purpose));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            logger.LogWarning("Gmail SMTP delivery failed for MediCore {Purpose} ({ExceptionType}); no automatic retry was attempted.",
                PurposeName(purpose), ex.GetType().Name);
            throw new EmailProviderUnavailableException("Email delivery is temporarily unavailable.");
        }
    }

    internal static MimeMessage CreateMessage(GmailSmtpEmailSettings settings, string email, string code, string purpose)
    {
        var (html, text) = ResendEmailSender.RenderTemplate(purpose, code, settings.PublicAppUrl);
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("MediCore", settings.Username));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = purpose switch
        {
            "password-reset" => "Reset your MediCore password",
            "doctor-invitation" => "Activate your MediCore doctor account",
            _ => "Verify your MediCore email"
        };
        message.Body = new BodyBuilder { HtmlBody = html, TextBody = text }.ToMessageBody();
        return message;
    }

    private static string PurposeName(string purpose) => purpose == "password-reset" ? "password-reset" : "verification";
}

public static class EmailProviderConfiguration
{
    public static bool IsConfigured(IConfiguration configuration, IHostEnvironment environment) =>
        ResendEmailSettings.TryCreate(configuration, environment, out _) ||
        GmailSmtpEmailSettings.TryCreate(configuration, environment, out _);
}
