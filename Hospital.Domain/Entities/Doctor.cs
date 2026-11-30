namespace Hospital.Domain.Entities;

public class Doctor
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public string? Name { get; set; }
    public string? Specialty { get; set; }
    public int? SpecialtyId { get; set; }
    public Specialty? SpecialtyInfo { get; set; }
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string? MedicalLicenseNumber { get; set; }
    public string? Qualifications { get; set; }
    public int YearsOfExperience { get; set; }
    public decimal ConsultationFee { get; set; }
    public string? Biography { get; set; }
    public string EmploymentStatus { get; set; } = "Full-time";
    public bool IsActive { get; set; } = true;
    public string? ProfileImagePath { get; set; }
    public ICollection<Patient> Patients { get; set; } = new List<Patient>();
}
