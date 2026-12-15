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

    public async Task<PatientClinicalProfileDTO> GetClinicalProfileAsync(int userId, CancellationToken ct = default)
    {
        var patient = await RequirePatient(userId, ct);
        return new(patient.Id, patient.BloodType,
            (await repository.GetPatientClinicalFactsAsync(patient.Id, ct)).Select(Map).ToList(),
            (await repository.GetPatientVitalSignsAsync(patient.Id, ct)).Select(Map).ToList());
    }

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
        (await repository.GetDoctorDirectoryAsync(search, ct))
            .Select(d => new DoctorSummaryDTO(d.Id, d.Name, d.SpecialtyInfo?.Name ?? d.Specialty)).ToList();

    public async Task<List<AvailableSlotDTO>> GetAvailableSlotsAsync(int doctorId, DateOnly date, CancellationToken ct = default)
    {
        var todayClinic = ClinicTime.ClinicDate(DateTime.UtcNow);
        if (date < todayClinic || date > todayClinic.AddDays(90)) return [];
        var schedules = await repository.GetDoctorAvailabilityAsync(doctorId, ct);
        var schedule = schedules.FirstOrDefault(x => x.DayOfWeek == (int)date.DayOfWeek);
        if (schedule is null) return [];
        // Working hours are clinic (Cairo) times of day; convert the requested clinic date to UTC instants.
        var from = ClinicTime.FromClinic(date.ToDateTime(schedule.StartsAtUtc));
        var to = ClinicTime.FromClinic(date.ToDateTime(schedule.EndsAtUtc));
        var off = await repository.GetDoctorTimeOffAsync(doctorId, from, to, ct);
        var booked = await repository.GetBookedSlotsAsync(doctorId, from, to, ct);
        return AvailabilitySlotBuilder.Build(from, to, booked, off, DateTime.UtcNow);
    }

    public async Task<List<DoctorAvailabilityDTO>> GetDoctorAvailabilityAsync(int userId, CancellationToken ct = default)
    {
        var doctor = await RequireDoctor(userId, ct);
        return (await repository.GetDoctorAvailabilityAsync(doctor.Id, ct)).Select(x => new DoctorAvailabilityDTO(x.DayOfWeek, x.StartsAtUtc, x.EndsAtUtc)).ToList();
    }

    public async Task<bool> SetDoctorAvailabilityAsync(int userId, IReadOnlyList<DoctorAvailabilityDTO> availability, CancellationToken ct = default)
    {
        var doctor = await RequireDoctor(userId, ct);
        if (availability.Count > 7 || availability.Any(x => x.DayOfWeek is < 0 or > 6 || x.StartsAt >= x.EndsAt
                || x.StartsAt.Minute % 30 != 0 || x.StartsAt.Second != 0 || x.EndsAt.Minute % 30 != 0 || x.EndsAt.Second != 0)
            || availability.Select(x => x.DayOfWeek).Distinct().Count() != availability.Count)
            throw new ArgumentException("Provide at most one valid working-hours range per weekday, aligned to 30-minute slots.");
        var proposed = availability.ToDictionary(x => x.DayOfWeek);
        var activeAppointments = (await repository.GetDoctorAppointmentsAsync(doctor.Id, ct))
            .Where(x => x.StartsAt > DateTime.UtcNow && x.Status is "Pending" or "Confirmed");
        if (activeAppointments.Any(x => !FitsClinicHours(proposed, x.StartsAt)))
            throw new ConflictException("The proposed working hours would invalidate a pending or confirmed appointment. Resolve those appointments first.");
        await repository.ReplaceDoctorAvailabilityAsync(doctor.Id, availability.Select(x => new DoctorAvailability { DoctorId = doctor.Id, DayOfWeek = x.DayOfWeek, StartsAtUtc = x.StartsAt, EndsAtUtc = x.EndsAt }).ToList(), ct);
        return true;
    }

    public async Task<bool> AddDoctorTimeOffAsync(int userId, DoctorTimeOffWriteDTO timeOff, CancellationToken ct = default)
    {
        var doctor = await RequireDoctor(userId, ct);
        if (timeOff.StartsAtUtc.Kind == DateTimeKind.Unspecified || timeOff.EndsAtUtc.Kind == DateTimeKind.Unspecified
            || timeOff.StartsAtUtc >= timeOff.EndsAtUtc || timeOff.StartsAtUtc <= DateTime.UtcNow
            || (timeOff.EndsAtUtc - timeOff.StartsAtUtc).TotalDays > 31 || timeOff.Reason?.Length > 300)
            throw new ArgumentException("Provide a future UTC unavailable period no longer than 31 days and a reason up to 300 characters.");
        var start = timeOff.StartsAtUtc.ToUniversalTime(); var end = timeOff.EndsAtUtc.ToUniversalTime();
        if ((await repository.GetDoctorAppointmentsAsync(doctor.Id, ct)).Any(x => x.Status is "Pending" or "Confirmed" && x.StartsAt < end && x.StartsAt.AddMinutes(30) > start))
            throw new ConflictException("This unavailable period overlaps a pending or confirmed appointment. Resolve the appointment first.");
        await repository.AddDoctorTimeOffAsync(new DoctorTimeOff { DoctorId = doctor.Id, StartsAtUtc = start, EndsAtUtc = end, Reason = timeOff.Reason?.Trim() }, ct);
        return true;
    }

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
    public async Task<DoctorPatientChartDTO?> GetPatientChartAsync(int userId, int patientId, CancellationToken ct = default)
    {
        var doctor = await RequireDoctor(userId, ct);
        var patient = await repository.GetAssignedPatientAsync(doctor.Id, patientId, ct);
        if (patient is null) return null;
        return new DoctorPatientChartDTO(
            patient.Id, patient.Name, patient.Age, patient.Gender, patient.BloodType, patient.PhoneNumber,
            (await repository.GetMedicalHistoryAsync(patient.Id, ct)).Select(Map).ToList(),
            (await repository.GetPrescriptionsAsync(patient.Id, ct)).Select(Map).ToList(),
            (await repository.GetLabResultsAsync(patient.Id, ct)).Select(Map).ToList(),
            (await repository.GetPatientClinicalFactsAsync(patient.Id, ct)).Select(Map).ToList(),
            (await repository.GetPatientVitalSignsAsync(patient.Id, ct)).Select(Map).ToList());
    }

    public async Task<MedicalRecordDTO?> AddMedicalRecordAsync(int userId, int patientId, MedicalRecordCreateDTO request, CancellationToken ct = default)
    {
        var doctor = await RequireDoctor(userId, ct);
        var patient = await repository.GetAssignedPatientAsync(doctor.Id, patientId, ct); if (patient is null) return null;
        var record = new MedicalRecord { PatientId = patient.Id, DoctorId = doctor.Id, RecordType = request.RecordType.Trim(), Description = request.Description.Trim(),
            Diagnosis = request.Diagnosis?.Trim(), ClinicalNotes = request.ClinicalNotes?.Trim(), TreatmentPlan = request.TreatmentPlan?.Trim(),
            FollowUpRecommendation = request.FollowUpRecommendation?.Trim() };
        repository.AddMedicalRecord(record); await repository.SaveChangesAsync(ct);
        return Map(record);
    }
    public async Task<PatientClinicalFactDTO?> AddClinicalFactAsync(int userId, int patientId, ClinicalFactCreateDTO request, CancellationToken ct = default)
    {
        var doctor = await RequireDoctor(userId, ct);
        var patient = await repository.GetAssignedPatientAsync(doctor.Id, patientId, ct); if (patient is null) return null;
        var fact = new PatientClinicalFact { PatientId = patient.Id, DoctorId = doctor.Id, Kind = request.Kind, Name = request.Name.Trim(), Details = request.Details?.Trim() };
        repository.AddClinicalFact(fact); await repository.SaveChangesAsync(ct); return Map(fact);
    }
    public async Task<PatientVitalSignDTO?> AddVitalSignAsync(int userId, int patientId, VitalSignCreateDTO request, CancellationToken ct = default)
    {
        if (request.TemperatureCelsius is null && request.PulseBpm is null && request.SystolicMmHg is null && request.DiastolicMmHg is null &&
            request.RespiratoryRate is null && request.WeightKg is null && request.HeightCm is null && request.OxygenSaturationPercent is null)
            throw new ArgumentException("Enter at least one vital sign.");
        if ((request.SystolicMmHg is null) != (request.DiastolicMmHg is null)) throw new ArgumentException("Enter both systolic and diastolic blood pressure.");
        var doctor = await RequireDoctor(userId, ct);
        var patient = await repository.GetAssignedPatientAsync(doctor.Id, patientId, ct); if (patient is null) return null;
        var vital = new PatientVitalSign { PatientId = patient.Id, DoctorId = doctor.Id, TemperatureCelsius = request.TemperatureCelsius,
            PulseBpm = request.PulseBpm, SystolicMmHg = request.SystolicMmHg, DiastolicMmHg = request.DiastolicMmHg,
            RespiratoryRate = request.RespiratoryRate, WeightKg = request.WeightKg, HeightCm = request.HeightCm,
            OxygenSaturationPercent = request.OxygenSaturationPercent };
        repository.AddVitalSign(vital); await repository.SaveChangesAsync(ct); return Map(vital);
    }
    public async Task<bool> SetPatientBloodTypeAsync(int userId, int patientId, string bloodType, CancellationToken ct = default)
    {
        var normalized = bloodType.Trim().ToUpperInvariant();
        if (normalized is not ("A+" or "A-" or "B+" or "B-" or "AB+" or "AB-" or "O+" or "O-" or "UNKNOWN"))
            throw new ArgumentException("Select a valid blood type.");
        var doctor = await RequireDoctor(userId, ct);
        var patient = await repository.GetAssignedPatientAsync(doctor.Id, patientId, ct); if (patient is null) return false;
        patient.BloodType = normalized;
        repository.AddClinicalFact(new PatientClinicalFact { PatientId = patient.Id, DoctorId = doctor.Id, Kind = "ImportantNote", Name = "Blood type recorded", Details = normalized });
        await repository.SaveChangesAsync(ct); return true;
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

    private static bool FitsClinicHours(IReadOnlyDictionary<int, DoctorAvailabilityDTO> proposed, DateTime startsAtUtc)
    {
        var clinicStart = ClinicTime.ToClinic(startsAtUtc);
        return proposed.TryGetValue((int)clinicStart.DayOfWeek, out var hours)
            && TimeOnly.FromDateTime(clinicStart) >= hours.StartsAt
            && TimeOnly.FromDateTime(clinicStart.AddMinutes(30)) <= hours.EndsAt;
    }

    private async Task<Patient> RequirePatient(int userId, CancellationToken ct) => await repository.GetPatientForUserAsync(userId, includeDoctor: true, ct)
        ?? throw new NotFoundException("Complete your patient profile to use the portal.");
    private async Task<Doctor> RequireDoctor(int userId, CancellationToken ct) => await repository.GetDoctorForUserAsync(userId, ct)
        ?? throw new NotFoundException("This Doctor account is not linked to a doctor profile.");
    private static void Apply(Patient patient, PatientProfileWriteDTO request)
    {
        var today = DateTime.UtcNow.Date;
        if (request.DateOfBirth is null && request.Age is null) throw new ArgumentException("Enter your date of birth.");
        if (request.DateOfBirth is DateTime dob && (dob.Date > today || dob.Date < today.AddYears(-130))) throw new ArgumentException("Enter a valid date of birth.");
        patient.Name = request.Name.Trim(); patient.Gender = request.Gender.Trim();
        if (request.DateOfBirth is DateTime dateOfBirth)
        {
            patient.DateOfBirth = dateOfBirth.Date;
            patient.Age = CalculateAge(dateOfBirth.Date, today);
        }
        else patient.Age = request.Age!.Value;
        patient.Address = request.Address?.Trim(); patient.PhoneNumber = request.PhoneNumber?.Trim(); patient.EmergencyContact = request.EmergencyContact?.Trim();
    }
    private static PatientProfileDTO Map(Patient p) => new(p.Id, p.Name, p.User?.Email, p.Age, p.DateOfBirth, p.Gender ?? string.Empty,
        p.Address, p.PhoneNumber, p.EmergencyContact, p.User?.CreatedAtUtc,
        p.DoctorId is null ? null : new DoctorSummaryDTO(p.DoctorId.Value, p.Doctor?.Name, p.Doctor?.Specialty));
    private static PatientProfileDTO? MapOptional(Patient? p) => p is null ? null : Map(p);
    private static AppointmentDTO Map(Appointment a) => new(a.Id, a.DoctorId, a.Doctor?.Name, a.Doctor?.Specialty, a.StartsAt, a.Status, a.Reason);
    private static MedicalRecordDTO Map(MedicalRecord r) => new(r.Id, r.RecordType, r.Description, r.Diagnosis, r.ClinicalNotes, r.TreatmentPlan, r.FollowUpRecommendation, r.RecordedAt, r.Doctor?.Name);
    private static PatientClinicalFactDTO Map(PatientClinicalFact f) => new(f.Id, f.Kind, f.Name, f.Details, f.RecordedAtUtc, f.Doctor?.Name);
    private static PatientVitalSignDTO Map(PatientVitalSign v) => new(v.Id, v.TemperatureCelsius, v.PulseBpm, v.SystolicMmHg, v.DiastolicMmHg,
        v.RespiratoryRate, v.WeightKg, v.HeightCm, v.OxygenSaturationPercent, v.RecordedAtUtc, v.Doctor?.Name);
    private static int CalculateAge(DateTime dob, DateTime today) => today.Year - dob.Year - (today < dob.AddYears(today.Year - dob.Year) ? 1 : 0);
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
