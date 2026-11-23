using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Dtos;

public class DoctorCreateDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string Specialty { get; set; } = string.Empty;
}
