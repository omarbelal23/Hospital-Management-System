using Hospital.Application.Dtos;

namespace Hospital.Application.Abstractions.Services;

public interface IPatientPortalService
{
    Task<PatientDashboardDTO> GetDashboardAsync(int userId, CancellationToken ct = default);
    Task<PatientProfileDTO?> GetProfileAsync(int userId, CancellationToken ct = default);
    Task<PatientClinicalProfileDTO> GetClinicalProfileAsync(int userId, CancellationToken ct = default);
    Task<PatientProfileDTO> CreateProfileAsync(int userId, PatientProfileWriteDTO request, CancellationToken ct = default);
    Task<PatientProfileDTO?> UpdateProfileAsync(int userId, PatientProfileWriteDTO request, CancellationToken ct = default);
    Task<List<DoctorSummaryDTO>> GetDoctorsAsync(string? search, CancellationToken ct = default);
    Task<List<AvailableSlotDTO>> GetAvailableSlotsAsync(int doctorId, DateOnly date, CancellationToken ct = default);
    Task<List<DoctorAvailabilityDTO>> GetDoctorAvailabilityAsync(int userId, CancellationToken ct = default);
    Task<bool> SetDoctorAvailabilityAsync(int userId, IReadOnlyList<DoctorAvailabilityDTO> availability, CancellationToken ct = default);
    Task<bool> AddDoctorTimeOffAsync(int userId, DoctorTimeOffWriteDTO timeOff, CancellationToken ct = default);
    Task<List<AppointmentDTO>> GetPatientAppointmentsAsync(int userId, CancellationToken ct = default);
    Task<AppointmentDTO> BookAppointmentAsync(int userId, AppointmentCreateDTO request, CancellationToken ct = default);
    Task<bool> CancelAppointmentAsync(int userId, int appointmentId, CancellationToken ct = default);
    Task<List<MedicalRecordDTO>> GetMedicalHistoryAsync(int userId, CancellationToken ct = default);
    Task<List<PrescriptionDTO>> GetPrescriptionsAsync(int userId, CancellationToken ct = default);
    Task<List<LabResultDTO>> GetLabResultsAsync(int userId, CancellationToken ct = default);
    Task<LabResultDownloadDTO?> DownloadLabResultAsync(int userId, int id, CancellationToken ct = default);
    Task<List<NotificationDTO>> GetNotificationsAsync(int userId, CancellationToken ct = default);
    Task<bool> MarkNotificationReadAsync(int userId, int id, CancellationToken ct = default);
    Task<List<DoctorAppointmentDTO>> GetDoctorAppointmentsAsync(int userId, CancellationToken ct = default);
    Task<string?> UpdateAppointmentStatusAsync(int userId, int id, string status, CancellationToken ct = default);
    Task<DoctorPatientChartDTO?> GetPatientChartAsync(int userId, int patientId, CancellationToken ct = default);
    Task<MedicalRecordDTO?> AddMedicalRecordAsync(int userId, int patientId, MedicalRecordCreateDTO request, CancellationToken ct = default);
    Task<PatientClinicalFactDTO?> AddClinicalFactAsync(int userId, int patientId, ClinicalFactCreateDTO request, CancellationToken ct = default);
    Task<PatientVitalSignDTO?> AddVitalSignAsync(int userId, int patientId, VitalSignCreateDTO request, CancellationToken ct = default);
    Task<bool> SetPatientBloodTypeAsync(int userId, int patientId, string bloodType, CancellationToken ct = default);
    Task<PrescriptionDTO?> AddPrescriptionAsync(int userId, int patientId, PrescriptionCreateDTO request, CancellationToken ct = default);
    Task<LabResultDTO?> AddLabResultAsync(int userId, int patientId, LabResultCreateDTO request, byte[]? file, string? fileName, string? contentType, CancellationToken ct = default);
}
