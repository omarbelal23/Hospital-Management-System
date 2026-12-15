using Hospital.Application;
using Hospital.Application.Abstractions.Repositories;
using Hospital.Application.Dtos;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class AdminRepository(HospitalDbContext db) : IAdminRepository
{
    public async Task<AdminOverviewDTO> GetOverviewAsync(DateTime todayStartUtc, DateTime todayEndUtc, CancellationToken ct = default)
    {
        var statusQuery = db.Appointments.AsNoTracking().GroupBy(a => a.Status)
            .Select(g => new AdminMetricDTO(g.Key, g.Count()));
        var statuses = await statusQuery.ToListAsync(ct);
        var since = new DateTime(todayStartUtc.Year, todayStartUtc.Month, 1).AddMonths(-11);
        var monthlyRows = await db.Appointments.AsNoTracking().Where(a => a.StartsAt >= since)
            .GroupBy(a => new { a.StartsAt.Year, a.StartsAt.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() }).ToListAsync(ct);
        var monthlyLookup = monthlyRows.ToDictionary(x => (x.Year, x.Month), x => x.Count);
        var monthly = Enumerable.Range(0, 12).Select(offset => since.AddMonths(offset))
            .Select(month => new AdminMonthDTO(month.ToString("yyyy-MM"), monthlyLookup.GetValueOrDefault((month.Year, month.Month))))
            .ToArray();
        var recentPatients = await db.Users.AsNoTracking().Where(u => u.Role == "Patient")
            .OrderByDescending(u => u.CreatedAtUtc).Take(6)
            .Select(u => new AdminRecentRegistrationDTO(u.Id, u.Patient == null ? "Patient" : u.Patient.Name ?? "Patient", u.Email ?? u.Username, u.CreatedAtUtc, u.EmailVerified, u.IsActive)).ToListAsync(ct);
        var recentAppointments = await db.Appointments.AsNoTracking().OrderByDescending(a => a.CreatedAt).Take(6)
            .Select(a => new AdminRecentAppointmentDTO(a.Id, a.Patient.Name ?? "Patient", a.Doctor.Name ?? "Doctor", a.StartsAt, a.Status)).ToListAsync(ct);
        return new AdminOverviewDTO(
            await db.Patients.CountAsync(ct),
            await db.Doctors.CountAsync(d => d.IsActive && (d.User == null || d.User.IsActive), ct),
            await db.Appointments.CountAsync(ct),
            await db.Appointments.CountAsync(a => a.StartsAt >= todayStartUtc && a.StartsAt < todayEndUtc, ct),
            await db.Appointments.CountAsync(a => a.Status == "Pending", ct),
            await db.Appointments.CountAsync(a => a.Status == "Completed", ct),
            await db.Appointments.CountAsync(a => a.Status == "Cancelled", ct),
            await db.Departments.CountAsync(ct), await db.Specialties.CountAsync(ct),
            recentPatients, recentAppointments, statuses, monthly);
    }

    public async Task<AdminPageDTO<AdminDoctorDTO>> GetDoctorsAsync(string? search, int? departmentId, int? specialtyId, bool? active, int page, int size, CancellationToken ct = default)
    {
        var query = db.Doctors.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(d => (d.Name != null && d.Name.Contains(term)) || (d.User != null && d.User.Email != null && d.User.Email.Contains(term)) ||
                (d.MedicalLicenseNumber != null && d.MedicalLicenseNumber.Contains(term)));
        }
        if (departmentId is not null) query = query.Where(d => d.DepartmentId == departmentId);
        if (specialtyId is not null) query = query.Where(d => d.SpecialtyId == specialtyId);
        if (active is not null) query = query.Where(d => d.IsActive == active && (d.User == null || d.User.IsActive == active));
        var total = await query.CountAsync(ct);
        // Order the entity query. Ordering the projected DTO cannot be translated by EF Core,
        // which is what made this endpoint return HTTP 500 for every request.
        var rows = await ProjectDoctors(query.OrderBy(d => d.Name).ThenBy(d => d.Id))
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new(rows, page, size, total);
    }

    public Task<AdminDoctorDTO?> GetDoctorAsync(int id, CancellationToken ct = default) => ProjectDoctors(db.Doctors.AsNoTracking().Where(d => d.Id == id)).SingleOrDefaultAsync(ct);

    private IQueryable<AdminDoctorDTO> ProjectDoctors(IQueryable<Doctor> query) => query.Select(d => new AdminDoctorDTO(
        d.Id, d.Name ?? "", d.User == null ? "" : (d.User.Email ?? d.User.Username), d.PhoneNumber, d.Gender, d.Address, d.DateOfBirth,
        d.MedicalLicenseNumber ?? "", d.Qualifications ?? "", d.YearsOfExperience, d.ConsultationFee, d.Biography,
        d.DepartmentId, d.Department == null ? null : d.Department.Name, d.SpecialtyId,
        d.SpecialtyInfo == null ? d.Specialty : d.SpecialtyInfo.Name,
        d.IsActive && (d.User == null || d.User.IsActive), d.EmploymentStatus,
        d.User != null && d.User.EmailVerified, db.Appointments.Count(a => a.DoctorId == d.Id), d.ProfileImagePath));

    public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken ct = default) => db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail || u.Username.ToUpper() == normalizedEmail, ct);
    public Task<User?> GetDoctorUserAsync(int doctorId, CancellationToken ct = default) => db.Doctors.Where(d => d.Id == doctorId).Select(d => d.User).SingleOrDefaultAsync(ct);
    public Task<EmailVerification?> GetLatestVerificationAsync(int userId, string purpose, CancellationToken ct = default) => db.EmailVerifications
        .Where(v => v.UserId == userId && v.Purpose == purpose).OrderByDescending(v => v.SentAtUtc).FirstOrDefaultAsync(ct);
    public async Task<bool> AddDoctorInvitationAsync(int doctorId, EmailVerification challenge, AdminAuditLog audit, CancellationToken ct = default)
    {
        var user = await db.Doctors.Where(d => d.Id == doctorId).Select(d => d.User).SingleOrDefaultAsync(ct);
        if (user is null || user.Role != "Doctor" || !user.IsActive || user.EmailVerified) return false;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        challenge.User = user; db.EmailVerifications.Add(challenge); db.AdminAuditLogs.Add(audit);
        await db.SaveChangesAsync(ct); audit.EntityId = doctorId.ToString(); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return true;
    }
    public Task<bool> LicenseExistsAsync(string license, int? exceptId = null, CancellationToken ct = default) => db.Doctors.AnyAsync(d => d.MedicalLicenseNumber == license && (exceptId == null || d.Id != exceptId), ct);
    public Task<bool> DepartmentSpecialtyIsActiveAsync(int departmentId, int specialtyId, CancellationToken ct = default) =>
        db.Specialties.AnyAsync(s => s.Id == specialtyId && s.DepartmentId == departmentId && s.IsActive && s.Department.IsActive, ct);
    public Task<string?> GetSpecialtyNameAsync(int specialtyId, CancellationToken ct = default) => db.Specialties.Where(s => s.Id == specialtyId).Select(s => s.Name).SingleOrDefaultAsync(ct);

    public async Task CreateDoctorAsync(User user, Doctor doctor, EmailVerification verification, AdminAuditLog audit, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.Users.Add(user); doctor.User = user; db.Doctors.Add(doctor); verification.User = user; db.EmailVerifications.Add(verification); db.AdminAuditLogs.Add(audit);
        await db.SaveChangesAsync(ct); audit.EntityId = doctor.Id.ToString(); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }

    public async Task<bool> UpdateDoctorAsync(int id, AdminDoctorWriteDTO request, AdminAuditLog audit, CancellationToken ct = default)
    {
        var doctor = await db.Doctors.Include(d => d.User).SingleOrDefaultAsync(d => d.Id == id, ct);
        if (doctor is null) return false;
        doctor.Name = request.FullName.Trim(); doctor.PhoneNumber = request.PhoneNumber.Trim(); doctor.DateOfBirth = request.DateOfBirth;
        doctor.Gender = request.Gender?.Trim(); doctor.Address = request.Address?.Trim(); doctor.MedicalLicenseNumber = request.MedicalLicenseNumber.Trim();
        doctor.Qualifications = request.Qualifications.Trim(); doctor.YearsOfExperience = request.YearsOfExperience; doctor.ConsultationFee = request.ConsultationFee;
        doctor.Biography = request.Biography?.Trim(); doctor.DepartmentId = request.DepartmentId; doctor.SpecialtyId = request.SpecialtyId;
        doctor.EmploymentStatus = request.EmploymentStatus;
        doctor.ProfileImagePath = request.ProfileImagePath?.Trim();
        // The legacy Specialty text column feeds older screens and the patient directory.
        // It used to be set to null here, which is why an edited doctor showed no specialty.
        doctor.Specialty = await db.Specialties.Where(s => s.Id == request.SpecialtyId).Select(s => s.Name).SingleOrDefaultAsync(ct);
        db.AdminAuditLogs.Add(audit); await db.SaveChangesAsync(ct); return true;
    }

    public async Task<bool> SetDoctorActiveAsync(int id, bool active, AdminAuditLog audit, CancellationToken ct = default)
    {
        var doctor = await db.Doctors.Include(d => d.User).SingleOrDefaultAsync(d => d.Id == id, ct);
        if (doctor is null) return false;
        doctor.IsActive = active;
        if (doctor.User is not null) doctor.User.IsActive = active;
        db.AdminAuditLogs.Add(audit); await db.SaveChangesAsync(ct); return true;
    }

    public async Task<AdminPageDTO<DepartmentDTO>> GetDepartmentsAsync(string? search, bool? active, int page, int size, CancellationToken ct = default)
    {
        var q = db.Departments.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(d => d.Name.Contains(search.Trim()));
        if (active is not null) q = q.Where(d => d.IsActive == active);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderBy(d => d.Name).Skip((page - 1) * size).Take(size)
            .Select(d => new DepartmentDTO(d.Id, d.Name, d.Description, d.Location, d.ContactNumber, d.IsActive, d.Doctors.Count, d.CreatedAtUtc)).ToListAsync(ct);
        return new(rows, page, size, total);
    }
    public async Task<DepartmentDTO> CreateDepartmentAsync(Department department, AdminAuditLog audit, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct); db.Departments.Add(department); db.AdminAuditLogs.Add(audit);
        await db.SaveChangesAsync(ct); audit.EntityId = department.Id.ToString(); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return new(department.Id, department.Name, department.Description, department.Location, department.ContactNumber, department.IsActive, 0, department.CreatedAtUtc);
    }
    public async Task<bool> UpdateDepartmentAsync(int id, Department department, AdminAuditLog audit, CancellationToken ct = default)
    {
        var entity = await db.Departments.SingleOrDefaultAsync(d => d.Id == id, ct); if (entity is null) return false;
        entity.Name = department.Name; entity.NormalizedName = department.NormalizedName; entity.Description = department.Description; entity.Location = department.Location; entity.ContactNumber = department.ContactNumber;
        db.AdminAuditLogs.Add(audit); await db.SaveChangesAsync(ct); return true;
    }
    public async Task<bool> SetDepartmentActiveAsync(int id, bool active, AdminAuditLog audit, CancellationToken ct = default)
    {
        var entity = await db.Departments.SingleOrDefaultAsync(d => d.Id == id, ct); if (entity is null) return false;
        if (!active)
        {
            var activeDoctors = await db.Doctors.CountAsync(d => d.DepartmentId == id && d.IsActive, ct);
            if (activeDoctors > 0)
                throw new InvalidOperationException(activeDoctors == 1
                    ? "This department still has 1 active doctor. Move that doctor to another department, or deactivate them first."
                    : $"This department still has {activeDoctors} active doctors. Move them to another department, or deactivate them first.");
        }
        entity.IsActive = active; db.AdminAuditLogs.Add(audit); await db.SaveChangesAsync(ct); return true;
    }
    public Task<bool> DepartmentNameExistsAsync(string normalizedName, int? exceptId = null, CancellationToken ct = default) =>
        db.Departments.AnyAsync(d => d.NormalizedName == normalizedName && (exceptId == null || d.Id != exceptId), ct);

    public async Task<AdminPageDTO<SpecialtyDTO>> GetSpecialtiesAsync(string? search, int? departmentId, bool? active, int page, int size, CancellationToken ct = default)
    {
        var q = db.Specialties.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(s => s.Name.Contains(search.Trim()));
        if (departmentId is not null) q = q.Where(s => s.DepartmentId == departmentId);
        if (active is not null) q = q.Where(s => s.IsActive == active);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderBy(s => s.Name).Skip((page - 1) * size).Take(size)
            .Select(s => new SpecialtyDTO(s.Id, s.Name, s.Description, s.DepartmentId, s.Department.Name, s.IsActive, s.Doctors.Count, s.CreatedAtUtc)).ToListAsync(ct);
        return new(rows, page, size, total);
    }
    public async Task<SpecialtyDTO> CreateSpecialtyAsync(Specialty specialty, AdminAuditLog audit, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct); specialty.Department = null!; db.Specialties.Add(specialty); db.AdminAuditLogs.Add(audit);
        await db.SaveChangesAsync(ct); audit.EntityId = specialty.Id.ToString(); await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        var departmentName = await db.Departments.Where(d => d.Id == specialty.DepartmentId).Select(d => d.Name).SingleAsync(ct);
        return new(specialty.Id, specialty.Name, specialty.Description, specialty.DepartmentId, departmentName, specialty.IsActive, 0, specialty.CreatedAtUtc);
    }
    public async Task<bool> UpdateSpecialtyAsync(int id, Specialty specialty, AdminAuditLog audit, CancellationToken ct = default)
    {
        var entity = await db.Specialties.SingleOrDefaultAsync(s => s.Id == id, ct); if (entity is null) return false;
        entity.Name = specialty.Name; entity.NormalizedName = specialty.NormalizedName; entity.Description = specialty.Description; entity.DepartmentId = specialty.DepartmentId;
        db.AdminAuditLogs.Add(audit); await db.SaveChangesAsync(ct); return true;
    }
    public async Task<bool> SetSpecialtyActiveAsync(int id, bool active, AdminAuditLog audit, CancellationToken ct = default)
    {
        var entity = await db.Specialties.SingleOrDefaultAsync(s => s.Id == id, ct); if (entity is null) return false;
        if (!active)
        {
            var activeDoctors = await db.Doctors.CountAsync(d => d.SpecialtyId == id && d.IsActive, ct);
            if (activeDoctors > 0)
                throw new InvalidOperationException(activeDoctors == 1
                    ? "This specialty still has 1 active doctor. Move that doctor to another specialty, or deactivate them first."
                    : $"This specialty still has {activeDoctors} active doctors. Move them to another specialty, or deactivate them first.");
        }
        entity.IsActive = active; db.AdminAuditLogs.Add(audit); await db.SaveChangesAsync(ct); return true;
    }
    public Task<bool> SpecialtyNameExistsAsync(string normalizedName, int? exceptId = null, CancellationToken ct = default) =>
        db.Specialties.AnyAsync(s => s.NormalizedName == normalizedName && (exceptId == null || s.Id != exceptId), ct);
    public Task<bool> ActiveDepartmentExistsAsync(int id, CancellationToken ct = default) => db.Departments.AnyAsync(d => d.Id == id && d.IsActive, ct);

    public async Task<AdminPageDTO<AdminPatientDTO>> GetPatientsAsync(string? search, bool? active, DateTime? registeredFrom, DateTime? registeredTo, int page, int size, CancellationToken ct = default)
    {
        var q = db.Patients.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(p => (p.Name != null && p.Name.Contains(term)) || (p.PhoneNumber != null && p.PhoneNumber.Contains(term)) ||
                p.Id.ToString() == term || (p.User != null && p.User.Email != null && p.User.Email.Contains(term)));
        }
        if (active is not null) q = q.Where(p => p.User == null || p.User.IsActive == active);
        if (registeredFrom is not null) q = q.Where(p => p.User != null && p.User.CreatedAtUtc >= registeredFrom);
        if (registeredTo is not null) q = q.Where(p => p.User != null && p.User.CreatedAtUtc < registeredTo.Value.Date.AddDays(1));
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(p => p.User == null ? DateTime.MinValue : p.User.CreatedAtUtc).ThenBy(p => p.Id)
            .Skip((page - 1) * size).Take(size).Select(p => new AdminPatientDTO(p.Id, p.Name ?? "", p.User == null ? null : p.User.Email,
                p.PhoneNumber, p.DateOfBirth, p.Gender, p.Address, p.EmergencyContact, p.User == null ? null : p.User.CreatedAtUtc,
                p.User == null ? null : p.User.EmailVerified, p.User == null || p.User.IsActive, p.DoctorId, p.Doctor == null ? null : p.Doctor.Name)).ToListAsync(ct);
        return new(rows, page, size, total);
    }
    public Task<AdminPatientDTO?> GetPatientAsync(int id, CancellationToken ct = default) => db.Patients.AsNoTracking().Where(p => p.Id == id)
        .Select(p => new AdminPatientDTO(p.Id, p.Name ?? "", p.User == null ? null : p.User.Email, p.PhoneNumber, p.DateOfBirth,
            p.Gender, p.Address, p.EmergencyContact, p.User == null ? null : p.User.CreatedAtUtc,
            p.User == null ? null : p.User.EmailVerified, p.User == null || p.User.IsActive, p.DoctorId, p.Doctor == null ? null : p.Doctor.Name))
        .SingleOrDefaultAsync(ct);
    public async Task<bool> SetPatientActiveAsync(int id, bool active, AdminAuditLog audit, CancellationToken ct = default)
    {
        var patient = await db.Patients.Include(p => p.User).SingleOrDefaultAsync(p => p.Id == id, ct); if (patient is null || patient.User is null) return false;
        patient.User.IsActive = active; db.AdminAuditLogs.Add(audit); await db.SaveChangesAsync(ct); return true;
    }

    public async Task<AdminPageDTO<AdminAppointmentDTO>> GetAppointmentsAsync(string? search, DateTime? from, DateTime? to, int? doctorId, int? patientId, int? departmentId, string? status, int page, int size, CancellationToken ct = default)
    {
        var q = db.Appointments.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(a => (a.Patient.Name != null && a.Patient.Name.Contains(search.Trim())) || (a.Doctor.Name != null && a.Doctor.Name.Contains(search.Trim())));
        if (from is not null) q = q.Where(a => a.StartsAt >= from);
        if (to is not null) q = q.Where(a => a.StartsAt < to.Value.Date.AddDays(1));
        if (doctorId is not null) q = q.Where(a => a.DoctorId == doctorId);
        if (patientId is not null) q = q.Where(a => a.PatientId == patientId);
        if (departmentId is not null) q = q.Where(a => a.Doctor.DepartmentId == departmentId);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(a => a.Status == status.Trim());
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(a => a.StartsAt).Skip((page - 1) * size).Take(size)
            .Select(a => new AdminAppointmentDTO(a.Id, a.StartsAt, a.CreatedAt, a.Status, a.Reason, a.CancellationReason,
                a.PatientId, a.Patient.Name ?? "Patient", a.Patient.User == null ? null : a.Patient.User.Email, a.DoctorId,
                a.Doctor.Name ?? "Doctor", a.Doctor.SpecialtyInfo == null ? a.Doctor.Specialty : a.Doctor.SpecialtyInfo.Name,
                a.Doctor.DepartmentId, a.Doctor.Department == null ? null : a.Doctor.Department.Name)).ToListAsync(ct);
        return new(rows, page, size, total);
    }
    public async Task<bool> CancelAppointmentAsync(int id, string reason, DateTime nowUtc, AdminAuditLog audit, CancellationToken ct = default)
    {
        var appointment = await db.Appointments.Include(a => a.Doctor).SingleOrDefaultAsync(a => a.Id == id, ct);
        if (appointment is null) return false;
        if (appointment.Status is "Cancelled" or "Completed" or "Rejected") throw new InvalidOperationException("The appointment is already in a final state and cannot be cancelled.");
        if (appointment.StartsAt <= nowUtc) throw new InvalidOperationException("This appointment has already started and can no longer be cancelled.");
        appointment.Status = "Cancelled"; appointment.CancellationReason = reason.Trim();
        // A doctor's cancellation already tells the patient; an admin's cancellation used to stay silent.
        db.PatientNotifications.Add(new PatientNotification
        {
            PatientId = appointment.PatientId,
            Title = "Appointment cancelled",
            Message = $"The hospital cancelled your appointment with {appointment.Doctor?.Name ?? "your doctor"} on {ClinicTime.Format(appointment.StartsAt)}. Reason: {appointment.CancellationReason}",
            Kind = "Appointment"
        });
        db.AdminAuditLogs.Add(audit); await db.SaveChangesAsync(ct); return true;
    }

    public async Task<AdminPageDTO<AdminAuditDTO>> GetAuditLogsAsync(string? search, DateTime? from, DateTime? to, int page, int size, CancellationToken ct = default)
    {
        var q = db.AdminAuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(a => a.Action.Contains(search.Trim()) || a.EntityType.Contains(search.Trim()) || a.EntityId.Contains(search.Trim()));
        if (from is not null) q = q.Where(a => a.OccurredAtUtc >= from);
        if (to is not null) q = q.Where(a => a.OccurredAtUtc < to.Value.Date.AddDays(1));
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(a => a.OccurredAtUtc).Skip((page - 1) * size).Take(size)
            .Select(a => new AdminAuditDTO(a.Id, a.ActorUserId, a.ActorRole, a.Action, a.EntityType, a.EntityId, a.OccurredAtUtc, a.SafeMetadataJson, a.IpAddress)).ToListAsync(ct);
        return new(rows, page, size, total);
    }
}
