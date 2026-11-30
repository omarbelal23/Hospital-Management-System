namespace Hospital.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? NormalizedEmail { get; set; }
    public bool EmailVerified { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string HashedPassword { get; set; } = string.Empty;
    public string Role { get; set; } = "Patient";
    public Patient? Patient { get; set; }
    public Doctor? Doctor { get; set; }
    public ICollection<EmailVerification> EmailVerifications { get; set; } = new List<EmailVerification>();
}
