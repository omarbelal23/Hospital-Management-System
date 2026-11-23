using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Dtos;

public sealed class PatientProfileWriteDTO
{
    [Required, StringLength(100, MinimumLength = 2)] public string Name { get; set; } = string.Empty;
    [Range(0, 130)] public int Age { get; set; }
    [Required, StringLength(30)] public string Gender { get; set; } = string.Empty;
    [StringLength(300)] public string? Address { get; set; }
    [RegularExpression(@"^\+?[0-9\s().-]{7,20}$")] public string? PhoneNumber { get; set; }
}

public sealed class AppointmentCreateDTO
{
    [Range(1, int.MaxValue)] public int DoctorId { get; set; }
    public DateTime StartsAt { get; set; }
    [StringLength(1000)] public string? Reason { get; set; }
}

public sealed class AppointmentStatusDTO
{
    [Required, RegularExpression("^(Confirmed|Rejected|Completed|Cancelled)$")] public string Status { get; set; } = string.Empty;
}

public sealed class MedicalRecordCreateDTO
{
    [Required, StringLength(200)] public string RecordType { get; set; } = "Visit";
    [Required, StringLength(2000)] public string Description { get; set; } = string.Empty;
}

public sealed class PrescriptionCreateDTO
{
    [Required, StringLength(200)] public string Medication { get; set; } = string.Empty;
    [Required, StringLength(100)] public string Dosage { get; set; } = string.Empty;
    [Required, StringLength(200)] public string Frequency { get; set; } = string.Empty;
    [Required, StringLength(100)] public string Duration { get; set; } = string.Empty;
}

public sealed class LabResultCreateDTO
{
    [Required, StringLength(200)] public string TestName { get; set; } = string.Empty;
    [StringLength(2000)] public string? ResultSummary { get; set; }
    [Required, RegularExpression("^(Available|Pending|Abnormal)$")] public string Status { get; set; } = "Available";
}

public sealed record PatientProfileDTO(int Id, string? Name, int Age, string Gender, string? Address, string? PhoneNumber, DoctorSummaryDTO? AssignedDoctor);
public sealed record DoctorSummaryDTO(int Id, string? Name, string? Specialty);
public sealed record AppointmentDTO(int Id, int DoctorId, string? DoctorName, string? Specialty, DateTime StartsAt, string Status, string? Reason);
public sealed record DoctorAppointmentDTO(int Id, int PatientId, string? PatientName, DateTime StartsAt, string Status, string? Reason);
public sealed record MedicalRecordDTO(int Id, string RecordType, string Description, DateTime RecordedAt, string? DoctorName);
public sealed record PrescriptionDTO(int Id, string Medication, string Dosage, string Frequency, string Duration, DateTime PrescribedAt, string? DoctorName);
public sealed record LabResultDTO(int Id, string TestName, string? ResultSummary, string Status, string? FileName, DateTime ResultDate, string? DoctorName, bool HasFile);
public sealed record NotificationDTO(int Id, string Title, string Message, string Kind, DateTime CreatedAt, DateTime? ReadAt);
public sealed record LabResultDownloadDTO(byte[] Content, string ContentType, string FileName);
public sealed record PatientDashboardDTO(PatientProfileDTO Profile, IReadOnlyList<AppointmentDTO> UpcomingAppointments,
    IReadOnlyList<AppointmentDTO> PreviousAppointments, IReadOnlyList<MedicalRecordDTO> MedicalRecords,
    IReadOnlyList<PrescriptionDTO> Prescriptions, IReadOnlyList<LabResultDTO> LabResults,
    IReadOnlyList<NotificationDTO> Notifications);
