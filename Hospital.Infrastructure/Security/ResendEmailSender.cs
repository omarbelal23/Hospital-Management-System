using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Net.Http.Json;
using Hospital.Application.Abstractions.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Hospital.Infrastructure.Security;

public sealed record ResendEmailSettings(string ApiKey, string From, Uri PublicAppUrl)
{
    public static bool TryCreate(IConfiguration configuration, IHostEnvironment environment, out ResendEmailSettings? settings)
    {
        settings = null;
        if (!string.Equals(configuration["Email:Provider"], "Resend", StringComparison.OrdinalIgnoreCase)) return false;

        var apiKey = configuration["Email:Resend:ApiKey"];
        var from = configuration["Email:From"];
        var publicAppUrlText = configuration["Email:PublicAppUrl"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(from) ||
            from.Contains('\r') || from.Contains('\n') ||
            string.IsNullOrWhiteSpace(publicAppUrlText) ||
            !Uri.TryCreate(publicAppUrlText, UriKind.Absolute, out var publicAppUrl) ||
            (publicAppUrl.Scheme != Uri.UriSchemeHttps &&
             !(environment.IsDevelopment() && publicAppUrl.Scheme == Uri.UriSchemeHttp &&
               (publicAppUrl.IsLoopback || publicAppUrl.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)))) ||
            publicAppUrl.AbsolutePath != "/" ||
            !string.IsNullOrEmpty(publicAppUrl.UserInfo) || !string.IsNullOrEmpty(publicAppUrl.Query) ||
            !string.IsNullOrEmpty(publicAppUrl.Fragment)) return false;

        try
        {
            _ = new MailAddress(from.Trim());
            settings = new ResendEmailSettings(apiKey, from.Trim(), publicAppUrl);
            return true;
        }
        catch (FormatException) { return false; }
    }

}

public sealed class ResendEmailSender(
    HttpClient httpClient,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<ResendEmailSender> logger) : IEmailSender
{
    private static readonly Uri ApiEndpoint = new("https://api.resend.com/emails");

    public async Task SendVerificationCodeAsync(string email, string code, string purpose, CancellationToken ct = default)
    {
        if (!ResendEmailSettings.TryCreate(configuration, environment, out var settings))
            throw new EmailProviderUnavailableException("Email delivery is not configured. Configure the Resend provider, sender, public app URL, and API key.");
        if (code.Length != 6 || !code.All(char.IsAsciiDigit))
            throw new ArgumentException("Email security codes must contain exactly six digits.", nameof(code));

        var subject = purpose switch
        {
            "password-reset" => "Reset your MediCore password",
            "doctor-invitation" => "Activate your MediCore doctor account",
            _ => "Verify your MediCore email"
        };
        var (html, text) = RenderTemplate(purpose, code, settings!.PublicAppUrl);
        var idempotencyKey = Guid.NewGuid().ToString("N");

        for (var attempt = 1; attempt <= 2; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, ApiEndpoint);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
            request.Headers.Add("Idempotency-Key", idempotencyKey);
            request.Content = JsonContent.Create(new ResendRequest(settings.From, [email], subject, html, text));

            HttpResponseMessage response;
            try
            {
                response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            }
            catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException) && !ct.IsCancellationRequested)
            {
                if (attempt == 1)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(250), ct);
                    continue;
                }
                logger.LogError("Resend request failed before a delivery response was received. Exception type: {ExceptionType}.", ex.GetType().Name);
                throw new EmailProviderUnavailableException("Email delivery is temporarily unavailable.", ex);
            }

            using (response)
            {
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<ResendResponse>(cancellationToken: ct);
                    logger.LogInformation("Resend accepted a MediCore {Purpose} message. Provider message id: {ProviderMessageId}.",
                        PurposeName(purpose), result?.Id ?? "unavailable");
                    return;
                }

                var statusCode = (int)response.StatusCode;
                if (attempt == 1 && (response.StatusCode == HttpStatusCode.RequestTimeout ||
                                     response.StatusCode == HttpStatusCode.TooManyRequests ||
                                     (int)response.StatusCode >= 500))
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(250), ct);
                    continue;
                }

                var requestId = response.Headers.TryGetValues("x-resend-id", out var ids) ? ids.FirstOrDefault() : null;
                logger.LogError("Resend rejected a MediCore security message with HTTP {StatusCode}. Provider request id: {ProviderRequestId}.", statusCode, requestId ?? "unavailable");
                throw new EmailProviderUnavailableException("Email delivery is temporarily unavailable.");
            }
        }

        throw new EmailProviderUnavailableException("Email delivery is temporarily unavailable.");
    }

    public static (string Html, string Text) RenderTemplate(string purpose, string code, Uri publicAppUrl)
    {
        var isReset = purpose == "password-reset";
        var isDoctorInvitation = purpose == "doctor-invitation";
        var action = isReset ? "reset your password" : isDoctorInvitation ? "activate your doctor account" : "verify your email address";
        var path = isReset ? "forgot-password" : isDoctorInvitation ? "activate-doctor" : "verify-email";
        var expiry = isDoctorInvitation ? "24 hours" : "10 minutes";
        var actionUrl = new Uri(publicAppUrl, path).AbsoluteUri;
        return (RenderHtml(action, code, actionUrl, expiry),
            $"Your MediCore code to {action} is {code}.\n\nThis code expires in {expiry} and can be used once.\n\nContinue at: {actionUrl}\n\nIf you did not request this, you can ignore this email.");
    }

    private static string RenderHtml(string action, string code, string actionUrl, string expiry)
    {
        var encodedUrl = WebUtility.HtmlEncode(actionUrl);
        var encodedAction = WebUtility.HtmlEncode(action);
        return $"<!doctype html><html lang=\"en\"><body style=\"margin:0;background:#f4f7fb;font-family:Arial,sans-serif;color:#1c2b39\"><div style=\"max-width:560px;margin:32px auto;padding:32px;background:#fff;border-radius:16px\"><div style=\"font-size:22px;font-weight:700;color:#087f8c\">MediCore</div><h1 style=\"font-size:22px;margin:28px 0 12px\">{encodedAction}</h1><p>Use this one-time security code:</p><p style=\"font-size:32px;font-weight:700;letter-spacing:8px;color:#0b6670\">{code}</p><p>This code expires in {expiry} and can be used once.</p><p><a href=\"{encodedUrl}\" style=\"color:#087f8c\">Continue securely</a></p><p style=\"font-size:13px;color:#5d6b78\">If you did not request this, you can ignore this email. No medical information is included in this message.</p></div></body></html>";
    }

    private static string PurposeName(string purpose) => purpose switch
    {
        "password-reset" => "password-reset",
        "doctor-invitation" => "doctor-invitation",
        _ => "verification"
    };

    private sealed record ResendRequest(string From, string[] To, string Subject, string Html, string Text);
    private sealed record ResendResponse(string? Id);
}
