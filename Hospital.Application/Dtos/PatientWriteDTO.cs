using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Dtos;

public sealed class PatientWriteDTO
{
    [Required, StringLength(100, MinimumLength = 2)] public string Name { get; set; } = string.Empty;
    [Range(0, 130)] public int Age { get; set; }
    [Required, StringLength(30)] public string Gender { get; set; } = string.Empty;
    [StringLength(300)] public string? Address { get; set; }
    [RegularExpression(@"^\+?[0-9\s().-]{7,20}$", ErrorMessage = "Enter a valid phone number.")] public string? PhoneNumber { get; set; }
    [Range(1, int.MaxValue)] public int? DoctorId { get; set; }
}
