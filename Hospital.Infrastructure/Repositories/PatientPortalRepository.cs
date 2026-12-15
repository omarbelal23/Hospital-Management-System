using System.Data;
using Hospital.Application;
using Hospital.Application.Abstractions.Repositories;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class PatientPortalRepository(HospitalDbContext db) : IPatientPortalRepository
{
    public Task<Patient?> GetPatientForUserAsync(int userId, bool includeDoctor = false, CancellationToken ct = default)
    {
        IQueryable<Patient> query = db.Patients.Include(p => p.User);
        if (includeDoctor) query = query.Include(p => p.Doctor);
        return query.FirstOrDefaultAsync(p => p.UserId == userId, ct);
    }
    public async Task AddPatientAsync(Patient patient, CancellationToken ct = default)
    {
        if (patient.UserId is int userId) patient.User = await db.Users.SingleAsync(u => u.Id == userId, ct);
        db.Patients.Add(patient); await db.SaveChangesAsync(ct);
    }
    public Task<List<Doctor>> GetDoctorDirectoryAsync(string? search, CancellationToken ct = default)
    {
        // Patients may only see doctors who can actually take an appointment: the doctor
        // record and its sign-in account must be active, and so must the department.
        var query = db.Doctors.AsNoTracking().Include(d => d.SpecialtyInfo)
            .Where(d => d.IsActive && (d.User == null || d.User.IsActive) && (d.Department == null || d.Department.IsActive));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(d => (d.Name != null && EF.Functions.Like(d.Name, pattern))
                || (d.SpecialtyInfo != null && EF.Functions.Like(d.SpecialtyInfo.Name, pattern))
                || (d.Specialty != null && EF.Functions.Like(d.Specialty, pattern)));
        }
        return query.OrderBy(d => d.Name).ToListAsync(ct);
    }
    public Task<List<Appointment>> GetPatientAppointmentsAsync(int patientId, CancellationToken ct = default) =>
        db.Appointments.AsNoTracking().Include(a => a.Doctor).Where(a => a.PatientId == patientId).OrderByDescending(a => a.StartsAt).ToListAsync(ct);

    public Task<List<DoctorAvailability>> GetDoctorAvailabilityAsync(int doctorId, CancellationToken ct = default) =>
        db.DoctorAvailabilities.AsNoTracking().Where(x => x.DoctorId == doctorId).OrderBy(x => x.DayOfWeek).ToListAsync(ct);

    public Task<List<DoctorTimeOff>> GetDoctorTimeOffAsync(int doctorId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        db.DoctorTimeOffs.AsNoTracking().Where(x => x.DoctorId == doctorId && x.StartsAtUtc < toUtc && x.EndsAtUtc > fromUtc).ToListAsync(ct);

    public Task<List<DateTime>> GetBookedSlotsAsync(int doctorId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        db.Appointments.AsNoTracking().Where(a => a.DoctorId == doctorId && a.StartsAt < toUtc && a.StartsAt.AddMinutes(30) > fromUtc && a.Status != "Cancelled" && a.Status != "Rejected" && a.Status != "Completed")
            .Select(a => a.StartsAt).ToListAsync(ct);

    public async Task ReplaceDoctorAvailabilityAsync(int doctorId, IReadOnlyList<DoctorAvailability> availability, CancellationToken ct = default)
    {
        var existing = await db.DoctorAvailabilities.Where(x => x.DoctorId == doctorId).ToListAsync(ct);
        db.DoctorAvailabilities.RemoveRange(existing);
        await db.DoctorAvailabilities.AddRangeAsync(availability, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddDoctorTimeOffAsync(DoctorTimeOff timeOff, CancellationToken ct = default)
    {
        db.DoctorTimeOffs.Add(timeOff);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> TryBookAppointmentAsync(Appointment appointment, PatientNotification notification, DateTime windowStart, DateTime windowEnd, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var active = db.Appointments.Where(a => a.Status != "Cancelled" && a.Status != "Rejected" && a.Status != "Completed");
        var end = appointment.StartsAt.AddMinutes(30);
        // Clinic working hours are Cairo wall-clock times; the appointment instant is UTC.
        var clinicStart = ClinicTime.ToClinic(appointment.StartsAt);
        var clinicEnd = clinicStart.AddMinutes(30);
        var scheduled = await db.DoctorAvailabilities.AnyAsync(x => x.DoctorId == appointment.DoctorId && x.DayOfWeek == (int)clinicStart.DayOfWeek
            && x.StartsAtUtc <= TimeOnly.FromDateTime(clinicStart) && x.EndsAtUtc >= TimeOnly.FromDateTime(clinicEnd), ct);
        var timeOff = await db.DoctorTimeOffs.AnyAsync(x => x.DoctorId == appointment.DoctorId && x.StartsAtUtc < end && x.EndsAtUtc > appointment.StartsAt, ct);
        var doctorConflict = await active.AnyAsync(a => a.DoctorId == appointment.DoctorId && a.StartsAt < end && a.StartsAt.AddMinutes(30) > appointment.StartsAt, ct);
        var patientConflict = await active.AnyAsync(a => a.PatientId == appointment.PatientId && a.StartsAt < end && a.StartsAt.AddMinutes(30) > appointment.StartsAt, ct);
        if (!scheduled || timeOff || doctorConflict || patientConflict) return false;
        db.Appointments.Add(appointment); db.PatientNotifications.Add(notification);
        try { await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return true; }
        catch (DbUpdateException) { return false; }
    }
    public Task<Appointment?> GetPatientAppointmentAsync(int patientId, int appointmentId, CancellationToken ct = default) =>
        db.Appointments.FirstOrDefaultAsync(a => a.Id == appointmentId && a.PatientId == patientId, ct);
    public Task<List<MedicalRecord>> GetMedicalHistoryAsync(int patientId, CancellationToken ct = default) =>
        db.MedicalRecords.AsNoTracking().Include(r => r.Doctor).Where(r => r.PatientId == patientId).OrderByDescending(r => r.RecordedAt).ToListAsync(ct);
    public Task<List<Prescription>> GetPrescriptionsAsync(int patientId, CancellationToken ct = default) =>
        db.Prescriptions.AsNoTracking().Include(r => r.Doctor).Where(r => r.PatientId == patientId).OrderByDescending(r => r.PrescribedAt).ToListAsync(ct);
    public Task<List<LabResult>> GetLabResultsAsync(int patientId, CancellationToken ct = default) =>
        db.LabResults.AsNoTracking().Include(r => r.Doctor).Where(r => r.PatientId == patientId).OrderByDescending(r => r.ResultDate).ToListAsync(ct);
    public Task<LabResult?> GetPatientLabResultAsync(int patientId, int id, CancellationToken ct = default) =>
        db.LabResults.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id && r.PatientId == patientId, ct);
    public Task<List<PatientNotification>> GetNotificationsAsync(int patientId, CancellationToken ct = default) =>
        db.PatientNotifications.AsNoTracking().Where(n => n.PatientId == patientId).OrderByDescending(n => n.CreatedAt).ToListAsync(ct);
    public Task<PatientNotification?> GetPatientNotificationAsync(int patientId, int id, CancellationToken ct = default) =>
        db.PatientNotifications.FirstOrDefaultAsync(n => n.Id == id && n.PatientId == patientId, ct);
    public Task<Doctor?> GetDoctorForUserAsync(int userId, CancellationToken ct = default) => db.Doctors.FirstOrDefaultAsync(d => d.UserId == userId, ct);
    public Task<List<Appointment>> GetDoctorAppointmentsAsync(int doctorId, CancellationToken ct = default) =>
        db.Appointments.AsNoTracking().Include(a => a.Patient).Where(a => a.DoctorId == doctorId).OrderBy(a => a.StartsAt).ToListAsync(ct);
    public Task<Appointment?> GetDoctorAppointmentAsync(int doctorId, int id, CancellationToken ct = default) =>
        db.Appointments.FirstOrDefaultAsync(a => a.Id == id && a.DoctorId == doctorId, ct);
    public Task<Patient?> GetAssignedPatientAsync(int doctorId, int patientId, CancellationToken ct = default) =>
        db.Patients.FirstOrDefaultAsync(p => p.Id == patientId && (p.DoctorId == doctorId || db.Appointments.Any(a => a.PatientId == p.Id && a.DoctorId == doctorId)), ct);
    public Task<List<PatientClinicalFact>> GetPatientClinicalFactsAsync(int patientId, CancellationToken ct = default) =>
        db.PatientClinicalFacts.AsNoTracking().Include(f => f.Doctor).Where(f => f.PatientId == patientId).OrderByDescending(f => f.RecordedAtUtc).ToListAsync(ct);
    public Task<List<PatientVitalSign>> GetPatientVitalSignsAsync(int patientId, CancellationToken ct = default) =>
        db.PatientVitalSigns.AsNoTracking().Include(v => v.Doctor).Where(v => v.PatientId == patientId).OrderByDescending(v => v.RecordedAtUtc).ToListAsync(ct);
    public void AddMedicalRecord(MedicalRecord record) => db.MedicalRecords.Add(record);
    public void AddClinicalFact(PatientClinicalFact fact) => db.PatientClinicalFacts.Add(fact);
    public void AddVitalSign(PatientVitalSign vitalSign) => db.PatientVitalSigns.Add(vitalSign);
    public void AddPrescription(Prescription prescription) => db.Prescriptions.Add(prescription);
    public void AddLabResult(LabResult result) => db.LabResults.Add(result);
    public void AddNotification(PatientNotification notification) => db.PatientNotifications.Add(notification);
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
