using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Dtos;

public sealed record AdminPageDTO<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalCount);
public sealed record AdminMetricDTO(string Name, int Count);
public sealed record AdminMonthDTO(string Month, int Count);
public sealed record AdminRecentRegistrationDTO(int Id, string Name, string Email, DateTime RegisteredAtUtc, bool EmailVerified, bool IsActive);
public sealed record AdminRecentAppointmentDTO(int Id, string PatientName, string DoctorName, DateTime StartsAt, string Status);
public sealed record AdminOverviewDTO(int TotalPatients, int ActiveDoctors, int TotalAppointments, int TodaysAppointments,
    int PendingAppointments, int CompletedAppointments, int CancelledAppointments, int Departments, int Specialties,
    IReadOnlyList<AdminRecentRegistrationDTO> RecentRegistrations, IReadOnlyList<AdminRecentAppointmentDTO> RecentAppointments,
    IReadOnlyList<AdminMetricDTO> AppointmentStatuses, IReadOnlyList<AdminMonthDTO> MonthlyAppointments);

public sealed class AdminDoctorWriteDTO
{
    [Required, StringLength(100, MinimumLength = 2)] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = string.Empty;
    [Required, RegularExpression("^(Full-time|Part-time|Contract)$")] public string EmploymentStatus { get; set; } = "Full-time";
    [Required, Phone, StringLength(30, MinimumLength = 7)] public string PhoneNumber { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    [StringLength(30)] public string? Gender { get; set; }
    [StringLength(300)] public string? Address { get; set; }
    [Required, StringLength(80, MinimumLength = 4)] public string MedicalLicenseNumber { get; set; } = string.Empty;
    [Required, StringLength(500, MinimumLength = 2)] public string Qualifications { get; set; } = string.Empty;
    [Range(0, 70)] public int YearsOfExperience { get; set; }
    [Range(typeof(decimal), "0", "1000000")] public decimal ConsultationFee { get; set; }
    [StringLength(3000)] public string? Biography { get; set; }
    [Range(1, int.MaxValue)] public int DepartmentId { get; set; }
    [Range(1, int.MaxValue)] public int SpecialtyId { get; set; }
    [StringLength(500)] public string? ProfileImagePath { get; set; }
}

public sealed record AdminDoctorDTO(int Id, string FullName, string Email, string? PhoneNumber, string? Gender,
    string? Address, DateTime? DateOfBirth, string LicenseNumber, string Qualifications, int YearsOfExperience,
    decimal ConsultationFee, string? Biography, int? DepartmentId, string? DepartmentName, int? SpecialtyId,
    string? SpecialtyName, bool IsActive, string EmploymentStatus, bool EmailVerified, int AppointmentCount,
    string? ProfileImagePath);

public sealed class DepartmentWriteDTO
{
    [Required, StringLength(120, MinimumLength = 2)] public string Name { get; set; } = string.Empty;
    [StringLength(1000)] public string? Description { get; set; }
    [StringLength(150)] public string? Location { get; set; }
    [Phone, StringLength(30)] public string? ContactNumber { get; set; }
}
public sealed record DepartmentDTO(int Id, string Name, string? Description, string? Location, string? ContactNumber, bool IsActive, int DoctorCount, DateTime CreatedAtUtc);

public sealed class SpecialtyWriteDTO
{
    [Required, StringLength(120, MinimumLength = 2)] public string Name { get; set; } = string.Empty;
    [StringLength(1000)] public string? Description { get; set; }
    [Range(1, int.MaxValue)] public int DepartmentId { get; set; }
}
public sealed record SpecialtyDTO(int Id, string Name, string? Description, int DepartmentId, string DepartmentName, bool IsActive, int DoctorCount, DateTime CreatedAtUtc);

public sealed record AdminPatientDTO(int Id, string FullName, string? Email, string? PhoneNumber, DateTime? DateOfBirth,
    string? Gender, string? Address, string? EmergencyContact, DateTime? RegisteredAtUtc, bool? EmailVerified,
    bool IsActive, int? DoctorId, string? DoctorName);
public sealed record AdminAppointmentDTO(int Id, DateTime StartsAt, DateTime CreatedAt, string Status, string? Reason,
    string? CancellationReason, int PatientId, string PatientName, string? PatientEmail, int DoctorId, string DoctorName,
    string? Specialty, int? DepartmentId, string? DepartmentName);
public sealed record AdminAuditDTO(long Id, int ActorUserId, string ActorRole, string Action, string EntityType,
    string EntityId, DateTime OccurredAtUtc, string? SafeMetadataJson, string? IpAddress);
public sealed class AppointmentCancelDTO { [Required, StringLength(500, MinimumLength = 3)] public string Reason { get; set; } = string.Empty; }
public sealed class AdminActiveDTO { [Required] public bool? IsActive { get; set; } }
public sealed record DoctorInvitationDTO(AdminDoctorDTO Doctor, bool InvitationSent, string InvitationStatus);
