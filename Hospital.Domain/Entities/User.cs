namespace Hospital.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string HashedPassword { get; set; } = string.Empty;
    public string Role { get; set; } = "Patient";
    public Patient? Patient { get; set; }
    public Doctor? Doctor { get; set; }
}
