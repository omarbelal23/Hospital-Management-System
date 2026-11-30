namespace Hospital.Domain.Entities;

public class Patient
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public int? DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    public string? Name { get; set; }
    public int Age { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Address { get; set; }
    public string? PhoneNumber { get; set; }
    public string? EmergencyContact { get; set; }
    public string? BloodType { get; set; }
}
