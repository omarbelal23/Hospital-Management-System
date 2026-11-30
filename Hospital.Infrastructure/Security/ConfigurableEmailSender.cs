using System.Net;
using System.Net.Mail;
using Hospital.Application.Abstractions.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Hospital.Infrastructure.Security;

public sealed class ConfigurableEmailSender(IConfiguration configuration, IHostEnvironment environment, ILogger<ConfigurableEmailSender> logger) : IEmailSender
{
    public async Task SendVerificationCodeAsync(string email, string code, string purpose, CancellationToken ct = default)
    {
        if (environment.IsDevelopment() && configuration["Email:DevelopmentMode"] == "Console")
        {
            logger.LogInformation("LOCAL EMAIL TEST to {Email}; purpose {Purpose}; code {Code}. Development only.", email, purpose, code);
            return;
        }

        var host = configuration["Email:Smtp:Host"];
        var sender = configuration["Email:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(sender) ||
            !int.TryParse(configuration["Email:Smtp:Port"], out var port) || port is < 1 or > 65535)
            throw new EmailProviderUnavailableException("Email delivery is not configured. Configure Email:From and Email:Smtp:Host/Port.");

        var message = new MailMessage(sender, email)
        {
            Subject = purpose == "password-reset" ? "MediCore password reset" : "Verify your MediCore email",
            Body = $"Your MediCore security code is {code}. It expires in 10 minutes. If you did not request this, ignore this message.",
            IsBodyHtml = false
        };
        using var client = new SmtpClient(host, port) { EnableSsl = true, DeliveryMethod = SmtpDeliveryMethod.Network };
        var username = configuration["Email:Smtp:Username"];
        var password = configuration["Email:Smtp:Password"];
        if (!string.IsNullOrWhiteSpace(username)) client.Credentials = new NetworkCredential(username, password);
        try { await client.SendMailAsync(message, ct); }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException)
        {
            logger.LogError("Email provider delivery failed for security message purpose {Purpose}.", purpose);
            throw new EmailProviderUnavailableException("Email delivery is temporarily unavailable.", ex);
        }
    }
}
