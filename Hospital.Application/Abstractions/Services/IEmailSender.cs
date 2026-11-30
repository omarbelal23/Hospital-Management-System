namespace Hospital.Application.Abstractions.Services;

public interface IEmailSender
{
    Task SendVerificationCodeAsync(string email, string code, string purpose, CancellationToken ct = default);
}

public sealed class EmailProviderUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
