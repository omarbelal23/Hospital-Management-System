using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Dtos;

public sealed class VerifyEmailDTO
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = string.Empty;
    [Required, RegularExpression("^[0-9]{6}$")] public string Code { get; set; } = string.Empty;
}

public sealed class EmailRequestDTO
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = string.Empty;
}

public sealed class PasswordResetVerifyDTO
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = string.Empty;
    [Required, RegularExpression("^[0-9]{6}$")] public string Code { get; set; } = string.Empty;
}

public sealed class ResetPasswordDTO
{
    [Required, StringLength(1024, MinimumLength = 16)] public string Ticket { get; set; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 12)] public string NewPassword { get; set; } = string.Empty;
    [Required, Compare(nameof(NewPassword))] public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class ActivateDoctorDTO
{
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = string.Empty;
    [Required, RegularExpression("^[0-9]{6}$")] public string Code { get; set; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 12)] public string Password { get; set; } = string.Empty;
    [Required, Compare(nameof(Password))] public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed record AuthFlowResult(bool Succeeded, string Message, DateTime? ResendAvailableAtUtc = null);

public sealed record PasswordResetTicketResult(bool Succeeded, string Message, string? Ticket = null, DateTime? ExpiresAtUtc = null);
