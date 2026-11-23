namespace Hospital.Domain.Entities;

public class Doctor
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public string? Name { get; set; }
    public string? Specialty { get; set; }
    public ICollection<Patient> Patients { get; set; } = new List<Patient>();
}
