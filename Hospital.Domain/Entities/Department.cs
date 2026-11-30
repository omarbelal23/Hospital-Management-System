namespace Hospital.Domain.Entities;

public sealed class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public string? ContactNumber { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();
    public ICollection<Specialty> Specialties { get; set; } = new List<Specialty>();
}
