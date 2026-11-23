using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Dtos;
public class RegisterDTO
{
    [Required, StringLength(50, MinimumLength = 3)]
    [RegularExpression(@"^[\p{L}\p{N}._-]+$", ErrorMessage = "Username may contain Arabic or Latin letters, numbers, dots, underscores, and hyphens. Spaces are not allowed.")]
    public string Username { get; set; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 12)] public string Password { get; set; } = string.Empty;
}
