using System.Security.Cryptography;
using Hospital.Application.Abstractions.Repositories;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Hospital.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Hospital.Application.Services;

public sealed class UserService(
    IUserRepository users,
    IPasswordHasher<User> passwordHasher,
    IPasswordHasher<EmailVerification> codeHasher,
    IJwtTokenService tokens,
    IEmailSender emailSender,
    IPasswordResetTicketService resetTickets,
    TimeProvider timeProvider) : IUserService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private const int MaximumAttempts = 5;
    private const string VerifyPurpose = "email-verification";
    private const string ResetPurpose = "password-reset";

    public async Task<string?> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var normalized = NormalizeEmail(email);
        var user = await users.GetByEmailAsync(normalized, ct);
        // Keep provisioned legacy staff accounts working during migration; patient login requires email.
        if (user is null) user = await users.GetByUsernameAsync(email.Trim(), ct);
        if (user is null || passwordHasher.VerifyHashedPassword(user, user.HashedPassword, password) == PasswordVerificationResult.Failed)
            return null;
        if (!user.IsActive) return null;
        if (user.Role.Equals("Patient", StringComparison.OrdinalIgnoreCase) && !user.EmailVerified) return null;
        return tokens.CreateToken(user);
    }

    public async Task RegisterAsync(RegisterDTO request, CancellationToken ct = default)
    {
        var email = request.Email.Trim();
        var normalized = NormalizeEmail(email);
        if (await users.GetByEmailAsync(normalized, ct) is not null || await users.GetByUsernameAsync(email, ct) is not null)
            throw new InvalidOperationException("An account with this email already exists.");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var code = CreateCode();
        var user = new User { Username = email, Email = email, NormalizedEmail = normalized, Role = "Patient", EmailVerified = false };
        user.HashedPassword = passwordHasher.HashPassword(user, request.Password);
        var verification = NewCodeRecord(user, VerifyPurpose, code, now);
        var patient = new Patient
        {
            Name = request.FullName.Trim(), PhoneNumber = request.PhoneNumber.Trim(), DateOfBirth = request.DateOfBirth.Date,
            Age = CalculateAge(request.DateOfBirth.Date, now.Date), Gender = request.Gender.Trim(), Address = request.Address.Trim(),
            EmergencyContact = request.EmergencyContact.Trim()
        };
        await users.CreatePatientRegistrationAsync(user, patient, verification, ct);
        await emailSender.SendVerificationCodeAsync(email, code, VerifyPurpose, ct);
    }

    public async Task<AuthFlowResult> VerifyEmailAsync(string email, string code, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(NormalizeEmail(email), ct);
        if (user is null) return InvalidCode();
        if (user.EmailVerified) return new(true, "Email is already verified.");
        var result = await ValidateCodeAsync(user, VerifyPurpose, code, ct);
        if (!result.Succeeded) return result;
        user.EmailVerified = true;
        var verification = await users.GetLatestVerificationAsync(user.Id, VerifyPurpose, ct);
        verification!.ConsumedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        await users.SaveChangesAsync(ct);
        return new(true, "Email verified. You can now sign in.");
    }

    public async Task<AuthFlowResult> ResendVerificationAsync(string email, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(NormalizeEmail(email), ct);
        if (user is null || user.EmailVerified) return new(true, "If the account can receive a verification message, one will be sent.");
        var challenge = await users.GetLatestVerificationAsync(user.Id, VerifyPurpose, ct);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (challenge is not null && now < challenge.SentAtUtc + ResendCooldown)
            return new(false, "Please wait before requesting another code.", challenge.SentAtUtc + ResendCooldown);
        var code = CreateCode();
        var next = NewCodeRecord(user, VerifyPurpose, code, now);
        await users.AddVerificationAsync(next, ct);
        await emailSender.SendVerificationCodeAsync(user.Email!, code, VerifyPurpose, ct);
        return new(true, "If the account can receive a verification message, one will be sent.", now + ResendCooldown);
    }

    public async Task<AuthFlowResult> RequestPasswordResetAsync(string email, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(NormalizeEmail(email), ct);
        if (user is null || !user.EmailVerified) return new(true, "If the verified account exists, a reset code will be sent.");
        var latest = await users.GetLatestVerificationAsync(user.Id, ResetPurpose, ct);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (latest is not null && now < latest.SentAtUtc + ResendCooldown)
            return new(false, "Please wait before requesting another code.", latest.SentAtUtc + ResendCooldown);
        var code = CreateCode();
        var challenge = NewCodeRecord(user, ResetPurpose, code, now);
        await users.AddVerificationAsync(challenge, ct);
        await emailSender.SendVerificationCodeAsync(user.Email!, code, ResetPurpose, ct);
        return new(true, "If the verified account exists, a reset code will be sent.", now + ResendCooldown);
    }

    public async Task<PasswordResetTicketResult> VerifyPasswordResetCodeAsync(string email, string code, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(NormalizeEmail(email), ct);
        // An unknown address and a wrong code answer identically, so the endpoint
        // cannot be used to discover which accounts exist.
        if (user is null || !user.EmailVerified) return new(false, InvalidCode().Message);
        var result = await ValidateCodeAsync(user, ResetPurpose, code, ct);
        if (!result.Succeeded) return new(false, result.Message);
        var ticket = resetTickets.Issue(user.Email!);
        return new(true, "Code accepted. Choose a new password.", ticket.Value, ticket.ExpiresAtUtc);
    }

    public async Task<AuthFlowResult> ResetPasswordAsync(string ticket, string newPassword, CancellationToken ct = default)
    {
        if (!IsStrongPassword(newPassword))
            return new(false, "Password must be 12–128 characters and contain a letter and a number.");
        if (!resetTickets.TryValidate(ticket, out var email)) return InvalidCode();
        var user = await users.GetByEmailAsync(NormalizeEmail(email), ct);
        if (user is null || !user.EmailVerified) return InvalidCode();
        var challenge = await users.GetLatestVerificationAsync(user.Id, ResetPurpose, ct);
        // The ticket is single use: a verified code can change the password once.
        if (challenge is null || challenge.ConsumedAtUtc is not null) return InvalidCode();
        challenge.ConsumedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        user.HashedPassword = passwordHasher.HashPassword(user, newPassword);
        await users.SaveChangesAsync(ct);
        return new(true, "Password updated. Sign in with the new password.");
    }

    public async Task<AuthFlowResult> ActivateDoctorAsync(string email, string code, string password, CancellationToken ct = default)
    {
        if (!IsStrongPassword(password)) return new(false, "Password must be 12–128 characters and contain a letter and a number.");
        var user = await users.GetByEmailAsync(NormalizeEmail(email), ct);
        if (user is null || !user.Role.Equals("Doctor", StringComparison.OrdinalIgnoreCase) || user.EmailVerified || !user.IsActive)
            return InvalidCode();
        var result = await ValidateCodeAsync(user, "doctor-invitation", code, ct);
        if (!result.Succeeded) return result;
        var challenge = await users.GetLatestVerificationAsync(user.Id, "doctor-invitation", ct);
        challenge!.ConsumedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        user.HashedPassword = passwordHasher.HashPassword(user, password);
        user.EmailVerified = true;
        await users.SaveChangesAsync(ct);
        return new(true, "Doctor account activated. You can now sign in.");
    }

    private async Task<AuthFlowResult> ValidateCodeAsync(User user, string purpose, string code, CancellationToken ct)
    {
        var challenge = await users.GetLatestVerificationAsync(user.Id, purpose, ct);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (challenge is null || challenge.ConsumedAtUtc is not null || challenge.ExpiresAtUtc <= now || challenge.FailedAttempts >= MaximumAttempts)
            return InvalidCode();
        if (codeHasher.VerifyHashedPassword(challenge, challenge.CodeHash, code) == PasswordVerificationResult.Failed)
        {
            challenge.FailedAttempts++;
            await users.SaveChangesAsync(ct);
            return InvalidCode();
        }
        return new(true, "Code accepted.");
    }

    private EmailVerification NewCodeRecord(User user, string purpose, string code, DateTime now)
    {
        var record = new EmailVerification { User = user, UserId = user.Id, Purpose = purpose, SentAtUtc = now, ExpiresAtUtc = now + CodeLifetime };
        record.CodeHash = codeHasher.HashPassword(record, code);
        return record;
    }

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();
    private static bool IsStrongPassword(string password) => password.Length is >= 12 and <= 128 && password.Any(char.IsLetter) && password.Any(char.IsDigit);
    private static string CreateCode() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    private static AuthFlowResult InvalidCode() => new(false, "The code is invalid, expired, or no longer usable.");
    private static int CalculateAge(DateTime dateOfBirth, DateTime today) => today.Year - dateOfBirth.Year - (today < dateOfBirth.AddYears(today.Year - dateOfBirth.Year) ? 1 : 0);
}
