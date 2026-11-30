using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Dtos;
public class LoginDTO
{
    // Email is used for patients; legacy provisioned staff may still submit their existing username.
    [Required, StringLength(254, MinimumLength = 3)] public string Email { get; set; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 1)] public string Password { get; set; } = string.Empty;
}
