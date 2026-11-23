using System.Data;
using Hospital.Application.Abstractions.Repositories;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class PatientPortalRepository(HospitalDbContext db) : IPatientPortalRepository
{
    public Task<Patient?> GetPatientForUserAsync(int userId, bool includeDoctor = false, CancellationToken ct = default)
    {
        IQueryable<Patient> query = db.Patients;
        if (includeDoctor) query = query.Include(p => p.Doctor);
        return query.FirstOrDefaultAsync(p => p.UserId == userId, ct);
    }
    public async Task AddPatientAsync(Patient patient, CancellationToken ct = default) { db.Patients.Add(patient); await db.SaveChangesAsync(ct); }
    public Task<List<Doctor>> GetDoctorDirectoryAsync(string? search, CancellationToken ct = default)
    {
        var query = db.Doctors.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(d => (d.Name != null && EF.Functions.Like(d.Name, pattern)) || (d.Specialty != null && EF.Functions.Like(d.Specialty, pattern)));
        }
        return query.OrderBy(d => d.Name).ToListAsync(ct);
    }
    public Task<List<Appointment>> GetPatientAppointmentsAsync(int patientId, CancellationToken ct = default) =>
        db.Appointments.AsNoTracking().Include(a => a.Doctor).Where(a => a.PatientId == patientId).OrderByDescending(a => a.StartsAt).ToListAsync(ct);

    public async Task<bool> TryBookAppointmentAsync(Appointment appointment, PatientNotification notification, DateTime windowStart, DateTime windowEnd, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var active = db.Appointments.Where(a => a.Status != "Cancelled" && a.Status != "Rejected" && a.Status != "Completed");
        var doctorConflict = await active.AnyAsync(a => a.DoctorId == appointment.DoctorId && a.StartsAt > windowStart && a.StartsAt < windowEnd, ct);
        var patientConflict = await active.AnyAsync(a => a.PatientId == appointment.PatientId && a.StartsAt > windowStart && a.StartsAt < windowEnd, ct);
        if (doctorConflict || patientConflict) return false;
        db.Appointments.Add(appointment); db.PatientNotifications.Add(notification);
        await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return true;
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
        db.Patients.FirstOrDefaultAsync(p => p.Id == patientId && p.DoctorId == doctorId, ct);
    public void AddMedicalRecord(MedicalRecord record) => db.MedicalRecords.Add(record);
    public void AddPrescription(Prescription prescription) => db.Prescriptions.Add(prescription);
    public void AddLabResult(LabResult result) => db.LabResults.Add(result);
    public void AddNotification(PatientNotification notification) => db.PatientNotifications.Add(notification);
    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
