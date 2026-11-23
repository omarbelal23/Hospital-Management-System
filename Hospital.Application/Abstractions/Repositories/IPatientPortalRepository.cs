using Hospital.Domain.Entities;

namespace Hospital.Application.Abstractions.Repositories;

public interface IPatientPortalRepository
{
    Task<Patient?> GetPatientForUserAsync(int userId, bool includeDoctor = false, CancellationToken ct = default);
    Task AddPatientAsync(Patient patient, CancellationToken ct = default);
    Task<List<Doctor>> GetDoctorDirectoryAsync(string? search, CancellationToken ct = default);
    Task<List<Appointment>> GetPatientAppointmentsAsync(int patientId, CancellationToken ct = default);
    Task<bool> TryBookAppointmentAsync(Appointment appointment, PatientNotification notification, DateTime windowStart, DateTime windowEnd, CancellationToken ct = default);
    Task<Appointment?> GetPatientAppointmentAsync(int patientId, int appointmentId, CancellationToken ct = default);
    Task<List<MedicalRecord>> GetMedicalHistoryAsync(int patientId, CancellationToken ct = default);
    Task<List<Prescription>> GetPrescriptionsAsync(int patientId, CancellationToken ct = default);
    Task<List<LabResult>> GetLabResultsAsync(int patientId, CancellationToken ct = default);
    Task<LabResult?> GetPatientLabResultAsync(int patientId, int labResultId, CancellationToken ct = default);
    Task<List<PatientNotification>> GetNotificationsAsync(int patientId, CancellationToken ct = default);
    Task<PatientNotification?> GetPatientNotificationAsync(int patientId, int notificationId, CancellationToken ct = default);
    Task<Doctor?> GetDoctorForUserAsync(int userId, CancellationToken ct = default);
    Task<List<Appointment>> GetDoctorAppointmentsAsync(int doctorId, CancellationToken ct = default);
    Task<Appointment?> GetDoctorAppointmentAsync(int doctorId, int appointmentId, CancellationToken ct = default);
    Task<Patient?> GetAssignedPatientAsync(int doctorId, int patientId, CancellationToken ct = default);
    void AddMedicalRecord(MedicalRecord record);
    void AddPrescription(Prescription prescription);
    void AddLabResult(LabResult result);
    void AddNotification(PatientNotification notification);
    Task SaveChangesAsync(CancellationToken ct = default);
}
