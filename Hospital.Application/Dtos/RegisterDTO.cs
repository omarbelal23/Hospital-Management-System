using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Dtos;

public sealed class RegisterDTO : IValidatableObject
{
    [Required, StringLength(100, MinimumLength = 2)] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = string.Empty;
    [Required, Phone, StringLength(30, MinimumLength = 7)] public string PhoneNumber { get; set; } = string.Empty;
    [Required] public DateTime DateOfBirth { get; set; }
    [Required, RegularExpression("^(Female|Male|Other|Prefer not to say)$")] public string Gender { get; set; } = string.Empty;
    [Required, StringLength(300, MinimumLength = 4)] public string Address { get; set; } = string.Empty;
    [Required, StringLength(150, MinimumLength = 3)] public string EmergencyContact { get; set; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 12)] public string Password { get; set; } = string.Empty;
    [Required, Compare(nameof(Password))] public string ConfirmPassword { get; set; } = string.Empty;
    [Range(typeof(bool), "true", "true", ErrorMessage = "You must accept the privacy policy.")] public bool AcceptPrivacyPolicy { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateOfBirth.Date >= DateTime.UtcNow.Date || DateOfBirth.Date < DateTime.UtcNow.Date.AddYears(-125))
            yield return new ValidationResult("Enter a valid date of birth.", [nameof(DateOfBirth)]);
        if (Password.Length >= 12 && (!Password.Any(char.IsLetter) || !Password.Any(char.IsDigit)))
            yield return new ValidationResult("Password must contain at least one letter and one number.", [nameof(Password)]);
    }
}
