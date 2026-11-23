namespace Hospital.Application.Dtos;
public class PatientDTO
{
    public int Id { get; set; }
    public int? DoctorId { get; set; }
    public string? Name { get; set; }
    public int Age { get; set; }

    public string Gender { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
}
