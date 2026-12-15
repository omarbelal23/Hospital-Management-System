using System.ComponentModel.DataAnnotations;

namespace Hospital.Application.Dtos;

public sealed class PatientProfileWriteDTO
{
    [Required, StringLength(100, MinimumLength = 2)] public string Name { get; set; } = string.Empty;
    [Range(0, 130)] public int? Age { get; set; }
    public DateTime? DateOfBirth { get; set; }
    [Required, StringLength(30)] public string Gender { get; set; } = string.Empty;
    [StringLength(300)] public string? Address { get; set; }
    [RegularExpression(@"^\+?[0-9\s().-]{7,20}$")] public string? PhoneNumber { get; set; }
    [StringLength(150)] public string? EmergencyContact { get; set; }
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

/// <summary>Working hours are clinic (Cairo) wall-clock times, not UTC.</summary>
public sealed record DoctorAvailabilityDTO(int DayOfWeek, TimeOnly StartsAt, TimeOnly EndsAt);
public sealed record DoctorTimeOffWriteDTO(DateTime StartsAtUtc, DateTime EndsAtUtc, string? Reason);
public sealed record AvailableSlotDTO(DateTime StartsAtUtc);

public sealed class MedicalRecordCreateDTO
{
    [Required, StringLength(200)] public string RecordType { get; set; } = "Visit";
    [Required, StringLength(2000)] public string Description { get; set; } = string.Empty;
    [StringLength(500)] public string? Diagnosis { get; set; }
    [StringLength(3000)] public string? ClinicalNotes { get; set; }
    [StringLength(2000)] public string? TreatmentPlan { get; set; }
    [StringLength(1000)] public string? FollowUpRecommendation { get; set; }
}

public sealed class ClinicalFactCreateDTO
{
    [Required, RegularExpression("^(Allergy|ChronicDisease|PreviousCondition|Surgery|CurrentMedication|FamilyHistory|ImportantNote)$")]
    public string Kind { get; set; } = string.Empty;
    [Required, StringLength(200, MinimumLength = 2)] public string Name { get; set; } = string.Empty;
    [StringLength(1000)] public string? Details { get; set; }
}

public sealed class VitalSignCreateDTO
{
    [Range(typeof(decimal), "25", "45")] public decimal? TemperatureCelsius { get; set; }
    [Range(20, 250)] public int? PulseBpm { get; set; }
    [Range(40, 300)] public int? SystolicMmHg { get; set; }
    [Range(20, 200)] public int? DiastolicMmHg { get; set; }
    [Range(4, 80)] public int? RespiratoryRate { get; set; }
    [Range(typeof(decimal), "0.5", "500")] public decimal? WeightKg { get; set; }
    [Range(typeof(decimal), "20", "260")] public decimal? HeightCm { get; set; }
    [Range(50, 100)] public int? OxygenSaturationPercent { get; set; }
}

public sealed class BloodTypeWriteDTO
{
    [Required, StringLength(8)] public string BloodType { get; set; } = string.Empty;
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

public sealed record PatientProfileDTO(int Id, string? Name, string? Email, int Age, DateTime? DateOfBirth, string Gender, string? Address,
    string? PhoneNumber, string? EmergencyContact, DateTime? RegisteredAtUtc, DoctorSummaryDTO? AssignedDoctor);
public sealed record DoctorSummaryDTO(int Id, string? Name, string? Specialty);
public sealed record AppointmentDTO(int Id, int DoctorId, string? DoctorName, string? Specialty, DateTime StartsAt, string Status, string? Reason);
public sealed record DoctorAppointmentDTO(int Id, int PatientId, string? PatientName, DateTime StartsAt, string Status, string? Reason);
public sealed record MedicalRecordDTO(int Id, string RecordType, string Description, string? Diagnosis, string? ClinicalNotes,
    string? TreatmentPlan, string? FollowUpRecommendation, DateTime RecordedAt, string? DoctorName);
public sealed record PatientClinicalFactDTO(int Id, string Kind, string Name, string? Details, DateTime RecordedAtUtc, string? DoctorName);
public sealed record PatientVitalSignDTO(int Id, decimal? TemperatureCelsius, int? PulseBpm, int? SystolicMmHg, int? DiastolicMmHg,
    int? RespiratoryRate, decimal? WeightKg, decimal? HeightCm, int? OxygenSaturationPercent, DateTime RecordedAtUtc, string? DoctorName);
public sealed record PatientClinicalProfileDTO(int PatientId, string? BloodType, IReadOnlyList<PatientClinicalFactDTO> Facts,
    IReadOnlyList<PatientVitalSignDTO> VitalSigns);
public sealed record PrescriptionDTO(int Id, string Medication, string Dosage, string Frequency, string Duration, DateTime PrescribedAt, string? DoctorName);
public sealed record LabResultDTO(int Id, string TestName, string? ResultSummary, string Status, string? FileName, DateTime ResultDate, string? DoctorName, bool HasFile);
public sealed record NotificationDTO(int Id, string Title, string Message, string Kind, DateTime CreatedAt, DateTime? ReadAt);
public sealed record LabResultDownloadDTO(byte[] Content, string ContentType, string FileName);
public sealed record DoctorPatientChartDTO(int PatientId, string? Name, int Age, string? Gender, string? BloodType, string? PhoneNumber,
    IReadOnlyList<MedicalRecordDTO> MedicalHistory, IReadOnlyList<PrescriptionDTO> Prescriptions, IReadOnlyList<LabResultDTO> LabResults,
    IReadOnlyList<PatientClinicalFactDTO> ClinicalFacts, IReadOnlyList<PatientVitalSignDTO> VitalSigns);
public sealed record PatientDashboardDTO(PatientProfileDTO Profile, IReadOnlyList<AppointmentDTO> UpcomingAppointments,
    IReadOnlyList<AppointmentDTO> PreviousAppointments, IReadOnlyList<MedicalRecordDTO> MedicalRecords,
    IReadOnlyList<PrescriptionDTO> Prescriptions, IReadOnlyList<LabResultDTO> LabResults,
    IReadOnlyList<NotificationDTO> Notifications);
