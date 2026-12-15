namespace Hospital.Application.Abstractions.Services;

public sealed record PasswordResetTicket(string Value, DateTime ExpiresAtUtc);

/// <summary>
/// Issues and validates the short-lived proof that a password-reset code was
/// verified. The ticket is what the password step consumes, so the reset code
/// never travels with the new password.
/// </summary>
public interface IPasswordResetTicketService
{
    PasswordResetTicket Issue(string email);

    bool TryValidate(string? ticket, out string email);
}
