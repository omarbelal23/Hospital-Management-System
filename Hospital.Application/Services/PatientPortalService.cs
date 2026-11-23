using Hospital.Application.Abstractions.Repositories;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Hospital.Application.Middlewares;
using Hospital.Domain.Entities;

namespace Hospital.Application.Services;

public sealed class PatientPortalService(IPatientPortalRepository repository) : IPatientPortalService
{
    public async Task<PatientDashboardDTO> GetDashboardAsync(int userId, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        var now = DateTime.UtcNow;
        var appointments = (await repository.GetPatientAppointmentsAsync(patient.Id, ct)).Select(Map).ToList();
        var history = (await repository.GetMedicalHistoryAsync(patient.Id, ct)).Take(5).Select(Map).ToList();
        var prescriptions = (await repository.GetPrescriptionsAsync(patient.Id, ct)).Take(5).Select(Map).ToList();
        var labs = (await repository.GetLabResultsAsync(patient.Id, ct)).Take(5).Select(Map).ToList();
        var notifications = (await repository.GetNotificationsAsync(patient.Id, ct)).Where(n => n.ReadAt is null).Take(5).Select(Map).ToList();
        return new(Map(patient), appointments.Where(a => a.StartsAt >= now && a.Status is not ("Cancelled" or "Rejected")).ToList(),
            appointments.Where(a => a.StartsAt < now || a.Status is "Cancelled" or "Rejected" or "Completed").ToList(),
            history, prescriptions, labs, notifications);
    }

    public async Task<PatientProfileDTO?> GetProfileAsync(int userId, CancellationToken ct = default) =>
        MapOptional(await repository.GetPatientForUserAsync(userId, includeDoctor: true, ct));

    public async Task<PatientProfileDTO> CreateProfileAsync(int userId, PatientProfileWriteDTO request, CancellationToken ct = default)
    {
        if (await repository.GetPatientForUserAsync(userId, ct: ct) is not null) throw new ConflictException("A patient profile already exists for this account.");
        var patient = new Patient { UserId = userId };
        Apply(patient, request);
        await repository.AddPatientAsync(patient, ct);
        return Map(patient);
    }

    public async Task<PatientProfileDTO?> UpdateProfileAsync(int userId, PatientProfileWriteDTO request, CancellationToken ct = default)
    {
        var patient = await repository.GetPatientForUserAsync(userId, includeDoctor: true, ct);
        if (patient is null) return null;
        Apply(patient, request); await repository.SaveChangesAsync(ct); return Map(patient);
    }

    public async Task<List<DoctorSummaryDTO>> GetDoctorsAsync(string? search, CancellationToken ct = default) =>
        (await repository.GetDoctorDirectoryAsync(search, ct)).Select(d => new DoctorSummaryDTO(d.Id, d.Name, d.Specialty)).ToList();

    public async Task<List<AppointmentDTO>> GetPatientAppointmentsAsync(int userId, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        return (await repository.GetPatientAppointmentsAsync(patient.Id, ct)).Select(Map).ToList();
    }

    public async Task<AppointmentDTO> BookAppointmentAsync(int userId, AppointmentCreateDTO request, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        if (request.StartsAt.Kind == DateTimeKind.Unspecified || request.StartsAt <= DateTime.UtcNow) throw new ArgumentException("Choose a future appointment time with a UTC offset.");
        var doctor = (await repository.GetDoctorDirectoryAsync(null, ct)).FirstOrDefault(d => d.Id == request.DoctorId);
        if (doctor is null) throw new ArgumentException("Doctor was not found.");
        var startsAt = request.StartsAt.ToUniversalTime();
        var appointment = new Appointment { PatientId = patient.Id, DoctorId = doctor.Id, StartsAt = startsAt, Reason = request.Reason?.Trim(), Status = "Pending" };
        var notice = new PatientNotification { PatientId = patient.Id, Title = "Appointment requested", Message = "Your appointment request is pending confirmation.", Kind = "Appointment" };
        if (!await repository.TryBookAppointmentAsync(appointment, notice, startsAt.AddMinutes(-30), startsAt.AddMinutes(30), ct))
            throw new ConflictException("The patient or selected doctor has a conflicting appointment. Choose another time.");
        return Map(appointment);
    }

    public async Task<bool> CancelAppointmentAsync(int userId, int appointmentId, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        var appointment = await repository.GetPatientAppointmentAsync(patient.Id, appointmentId, ct);
        if (appointment is null) return false;
        if (appointment.Status != "Pending" || appointment.StartsAt <= DateTime.UtcNow)
            throw new ConflictException("Only future pending appointment requests can be cancelled by the patient.");
        appointment.Status = "Cancelled";
        repository.AddNotification(new PatientNotification { PatientId = patient.Id, Title = "Appointment cancelled", Message = "Your appointment request was cancelled.", Kind = "Appointment" });
        await repository.SaveChangesAsync(ct);
        return true;
    }

    public async Task<List<MedicalRecordDTO>> GetMedicalHistoryAsync(int userId, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        return (await repository.GetMedicalHistoryAsync(patient.Id, ct)).Select(Map).ToList();
    }
    public async Task<List<PrescriptionDTO>> GetPrescriptionsAsync(int userId, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        return (await repository.GetPrescriptionsAsync(patient.Id, ct)).Select(Map).ToList();
    }
    public async Task<List<LabResultDTO>> GetLabResultsAsync(int userId, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        return (await repository.GetLabResultsAsync(patient.Id, ct)).Select(Map).ToList();
    }
    public async Task<LabResultDownloadDTO?> DownloadLabResultAsync(int userId, int id, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        var result = await repository.GetPatientLabResultAsync(patient.Id, id, ct);
        return result?.FileContent is null ? null : new(result.FileContent, result.FileContentType ?? "application/octet-stream", result.FileName ?? "lab-result");
    }
    public async Task<List<NotificationDTO>> GetNotificationsAsync(int userId, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        return (await repository.GetNotificationsAsync(patient.Id, ct)).Select(Map).ToList();
    }
    public async Task<bool> MarkNotificationReadAsync(int userId, int id, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        var notice = await repository.GetPatientNotificationAsync(patient.Id, id, ct);
        if (notice is null) return false;
        notice.ReadAt ??= DateTime.UtcNow; await repository.SaveChangesAsync(ct); return true;
    }

    public async Task<List<DoctorAppointmentDTO>> GetDoctorAppointmentsAsync(int userId, CancellationToken ct = default)
    {
        var doctor = await RequireDoctor(userId, ct);
        return (await repository.GetDoctorAppointmentsAsync(doctor.Id, ct))
            .Select(a => new DoctorAppointmentDTO(a.Id, a.PatientId, a.Patient.Name, a.StartsAt, a.Status, a.Reason)).ToList();
    }
    public async Task<string?> UpdateAppointmentStatusAsync(int userId, int id, string status, CancellationToken ct = default)
    {
        if (status is not ("Confirmed" or "Rejected" or "Completed" or "Cancelled")) throw new ArgumentException("Unsupported appointment status.");
        var doctor = await RequireDoctor(userId, ct);
        var appointment = await repository.GetDoctorAppointmentAsync(doctor.Id, id, ct);
        if (appointment is null) return null;
        if (appointment.Status is "Cancelled" or "Completed" or "Rejected") throw new ConflictException("This appointment can no longer be changed.");
        appointment.Status = status;
        repository.AddNotification(new PatientNotification { PatientId = appointment.PatientId, Title = "Appointment updated", Message = $"Your appointment status is now {status}.", Kind = "Appointment" });
        await repository.SaveChangesAsync(ct); return appointment.Status;
    }
    public async Task<MedicalRecordDTO?> AddMedicalRecordAsync(int userId, int patientId, MedicalRecordCreateDTO request, CancellationToken ct = default)
    {
        var doctor = await RequireDoctor(userId, ct);
        var patient = await repository.GetAssignedPatientAsync(doctor.Id, patientId, ct); if (patient is null) return null;
        var record = new MedicalRecord { PatientId = patient.Id, DoctorId = doctor.Id, RecordType = request.RecordType.Trim(), Description = request.Description.Trim() };
        repository.AddMedicalRecord(record); await repository.SaveChangesAsync(ct);
        return new(record.Id, record.RecordType, record.Description, record.RecordedAt, null);
    }
    public async Task<PrescriptionDTO?> AddPrescriptionAsync(int userId, int patientId, PrescriptionCreateDTO request, CancellationToken ct = default)
    {
        var doctor = await RequireDoctor(userId, ct);
        var patient = await repository.GetAssignedPatientAsync(doctor.Id, patientId, ct); if (patient is null) return null;
        var prescription = new Prescription { PatientId = patient.Id, DoctorId = doctor.Id, Medication = request.Medication.Trim(), Dosage = request.Dosage.Trim(), Frequency = request.Frequency.Trim(), Duration = request.Duration.Trim() };
        repository.AddPrescription(prescription);
        repository.AddNotification(new PatientNotification { PatientId = patient.Id, Title = "New prescription", Message = $"A prescription for {prescription.Medication} was added.", Kind = "Prescription" });
        await repository.SaveChangesAsync(ct); return new(prescription.Id, prescription.Medication, prescription.Dosage, prescription.Frequency, prescription.Duration, prescription.PrescribedAt, doctor.Name);
    }
    public async Task<LabResultDTO?> AddLabResultAsync(int userId, int patientId, LabResultCreateDTO request, byte[]? file, string? fileName, string? contentType, CancellationToken ct = default)
    {
        if (file is { Length: > 5 * 1024 * 1024 }) throw new ArgumentException("Result files must be 5 MB or smaller.");
        if (file is not null && !IsValidFile(file, contentType)) throw new ArgumentException("The uploaded file must be a valid PDF, PNG, or JPEG.");
        var doctor = await RequireDoctor(userId, ct);
        var patient = await repository.GetAssignedPatientAsync(doctor.Id, patientId, ct); if (patient is null) return null;
        var lab = new LabResult { PatientId = patient.Id, DoctorId = doctor.Id, TestName = request.TestName.Trim(), ResultSummary = request.ResultSummary?.Trim(), Status = request.Status, FileName = fileName, FileContentType = contentType, FileContent = file };
        repository.AddLabResult(lab);
        repository.AddNotification(new PatientNotification { PatientId = patient.Id, Title = "Laboratory result updated", Message = $"A result for {lab.TestName} was updated. Status: {lab.Status}.", Kind = "LabResult" });
        await repository.SaveChangesAsync(ct); return Map(lab);
    }

    private async Task<Patient> RequirePatient(int userId, CancellationToken ct) => await repository.GetPatientForUserAsync(userId, includeDoctor: true, ct)
        ?? throw new NotFoundException("Complete your patient profile to use the portal.");
    private async Task<Doctor> RequireDoctor(int userId, CancellationToken ct) => await repository.GetDoctorForUserAsync(userId, ct)
        ?? throw new NotFoundException("This Doctor account is not linked to a doctor profile.");
    private static void Apply(Patient patient, PatientProfileWriteDTO request)
    {
        patient.Name = request.Name.Trim(); patient.Age = request.Age; patient.Gender = request.Gender.Trim();
        patient.Address = request.Address?.Trim(); patient.PhoneNumber = request.PhoneNumber?.Trim();
    }
    private static PatientProfileDTO Map(Patient p) => new(p.Id, p.Name, p.Age, p.Gender ?? string.Empty, p.Address, p.PhoneNumber,
        p.DoctorId is null ? null : new DoctorSummaryDTO(p.DoctorId.Value, p.Doctor?.Name, p.Doctor?.Specialty));
    private static PatientProfileDTO? MapOptional(Patient? p) => p is null ? null : Map(p);
    private static AppointmentDTO Map(Appointment a) => new(a.Id, a.DoctorId, a.Doctor?.Name, a.Doctor?.Specialty, a.StartsAt, a.Status, a.Reason);
    private static MedicalRecordDTO Map(MedicalRecord r) => new(r.Id, r.RecordType, r.Description, r.RecordedAt, r.Doctor?.Name);
    private static PrescriptionDTO Map(Prescription r) => new(r.Id, r.Medication, r.Dosage, r.Frequency, r.Duration, r.PrescribedAt, r.Doctor?.Name);
    private static LabResultDTO Map(LabResult r) => new(r.Id, r.TestName, r.ResultSummary, r.Status, r.FileName, r.ResultDate, r.Doctor?.Name, r.FileContent is not null);
    private static NotificationDTO Map(PatientNotification n) => new(n.Id, n.Title, n.Message, n.Kind, n.CreatedAt, n.ReadAt);
    private static bool IsValidFile(byte[] file, string? contentType) => contentType switch
    {
        "application/pdf" => file.AsSpan().StartsWith("%PDF-"u8),
        "image/png" => file.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
        "image/jpeg" => file.Length >= 3 && file[0] == 255 && file[1] == 216 && file[2] == 255,
        _ => false
    };
}
