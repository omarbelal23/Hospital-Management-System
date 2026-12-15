using System.Security.Cryptography;
using System.Text.Json;
using Hospital.Application.Abstractions.Repositories;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Hospital.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Hospital.Application.Services;

public sealed class AdminService(
    IAdminRepository repository,
    IPasswordHasher<User> passwordHasher,
    IPasswordHasher<EmailVerification> codeHasher,
    IEmailSender emailSender,
    TimeProvider timeProvider) : IAdminService
{
    private static readonly TimeSpan InviteLifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan InviteCooldown = TimeSpan.FromSeconds(60);

    public Task<AdminOverviewDTO> GetOverviewAsync(CancellationToken ct = default)
    {
        // "Today" is the hospital's day, not a UTC day.
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var today = ClinicTime.ClinicDate(nowUtc);
        return repository.GetOverviewAsync(ClinicTime.ClinicDayStartUtc(today), ClinicTime.ClinicDayStartUtc(today.AddDays(1)), ct);
    }

    public Task<AdminPageDTO<AdminDoctorDTO>> GetDoctorsAsync(string? search, int? departmentId, int? specialtyId, bool? active, int page, int size, CancellationToken ct = default)
    { ValidatePage(page, size); return repository.GetDoctorsAsync(search, departmentId, specialtyId, active, page, size, ct); }
    public Task<AdminDoctorDTO?> GetDoctorAsync(int id, CancellationToken ct = default) => repository.GetDoctorAsync(id, ct);

    public async Task<DoctorInvitationDTO> CreateDoctorAsync(AdminDoctorWriteDTO request, int actorId, string? ip, CancellationToken ct = default)
    {
        var email = request.Email.Trim(); var normalized = Normalize(email); var license = request.MedicalLicenseNumber.Trim().ToUpperInvariant();
        if (await repository.EmailExistsAsync(normalized, ct)) throw new InvalidOperationException("An account with that email already exists.");
        if (await repository.LicenseExistsAsync(license, ct: ct)) throw new InvalidOperationException("That medical license number is already assigned.");
        if (!await repository.DepartmentSpecialtyIsActiveAsync(request.DepartmentId, request.SpecialtyId, ct))
            throw new ArgumentException("Select an active specialty in the selected active department.");
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var user = new User { Username = email, Email = email, NormalizedEmail = normalized, Role = "Doctor", EmailVerified = false, IsActive = true, CreatedAtUtc = now };
        var randomSetupSecret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        user.HashedPassword = passwordHasher.HashPassword(user, randomSetupSecret);
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new EmailVerification { User = user, Purpose = "doctor-invitation", SentAtUtc = now, ExpiresAtUtc = now + InviteLifetime };
        challenge.CodeHash = codeHasher.HashPassword(challenge, code);
        var specialty = await repository.GetSpecialtyNameAsync(request.SpecialtyId, ct);
        var doctor = MapDoctor(request, specialty, license);
        var audit = Audit(actorId, "DoctorCreated", "Doctor", "pending", ip, new { request.DepartmentId, request.SpecialtyId });
        await repository.CreateDoctorAsync(user, doctor, challenge, audit, ct);
        var invitationSent = true;
        try { await emailSender.SendVerificationCodeAsync(email, code, "doctor-invitation", ct); }
        catch (EmailProviderUnavailableException) { invitationSent = false; }
        var profile = await repository.GetDoctorAsync(doctor.Id, ct) ?? throw new InvalidOperationException("Created doctor could not be reloaded.");
        return new(profile, invitationSent, invitationSent ? "InvitationSent" : "PendingDelivery");
    }

    public async Task<bool> ResendDoctorInvitationAsync(int id, int actorId, string? ip, CancellationToken ct = default)
    {
        var user = await repository.GetDoctorUserAsync(id, ct);
        if (user is null || user.EmailVerified || !user.IsActive || string.IsNullOrWhiteSpace(user.Email)) return false;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var latest = await repository.GetLatestVerificationAsync(user.Id, "doctor-invitation", ct);
        if (latest is not null && now < latest.SentAtUtc + InviteCooldown) throw new InvalidOperationException("Wait 60 seconds between doctor invitations.");
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new EmailVerification { User = user, Purpose = "doctor-invitation", SentAtUtc = now, ExpiresAtUtc = now + InviteLifetime };
        challenge.CodeHash = codeHasher.HashPassword(challenge, code);
        var audit = Audit(actorId, "DoctorInvitationResent", "Doctor", id.ToString(), ip, new { invitationStatus = "pending" });
        if (!await repository.AddDoctorInvitationAsync(id, challenge, audit, ct)) return false;
        await emailSender.SendVerificationCodeAsync(user.Email, code, "doctor-invitation", ct);
        return true;
    }

    public async Task<bool> UpdateDoctorAsync(int id, AdminDoctorWriteDTO request, int actorId, string? ip, CancellationToken ct = default)
    {
        var current = await repository.GetDoctorAsync(id, ct); if (current is null) return false;
        if (!string.Equals(Normalize(current.Email), Normalize(request.Email), StringComparison.Ordinal))
            throw new InvalidOperationException("A doctor's sign-in email cannot be changed without a separate verified email-change flow.");
        var license = request.MedicalLicenseNumber.Trim().ToUpperInvariant();
        if (await repository.LicenseExistsAsync(license, id, ct)) throw new InvalidOperationException("That medical license number is already assigned.");
        if (!await repository.DepartmentSpecialtyIsActiveAsync(request.DepartmentId, request.SpecialtyId, ct))
            throw new ArgumentException("Select an active specialty in the selected active department.");
        var audit = Audit(actorId, "DoctorUpdated", "Doctor", id.ToString(), ip, new { fields = new[] { "profile", "department", "specialty", "license" } });
        return await repository.UpdateDoctorAsync(id, request, audit, ct);
    }

    public Task<bool> SetDoctorActiveAsync(int id, bool active, int actorId, string? ip, CancellationToken ct = default) =>
        repository.SetDoctorActiveAsync(id, active, Audit(actorId, active ? "DoctorActivated" : "DoctorDeactivated", "Doctor", id.ToString(), ip, new { active }), ct);

    public Task<AdminPageDTO<DepartmentDTO>> GetDepartmentsAsync(string? search, bool? active, int page, int size, CancellationToken ct = default)
    { ValidatePage(page, size); return repository.GetDepartmentsAsync(search, active, page, size, ct); }

    public async Task<DepartmentDTO> CreateDepartmentAsync(DepartmentWriteDTO request, int actorId, string? ip, CancellationToken ct = default)
    {
        var name = request.Name.Trim(); var normalized = Normalize(name);
        if (await repository.DepartmentNameExistsAsync(normalized, null, ct)) throw new InvalidOperationException("A department with that name already exists.");
        var entity = new Department { Name = name, NormalizedName = normalized, Description = request.Description?.Trim(), Location = request.Location?.Trim(), ContactNumber = request.ContactNumber?.Trim(), CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime };
        return await repository.CreateDepartmentAsync(entity, Audit(actorId, "DepartmentCreated", "Department", "pending", ip, new { fields = new[] { "name", "description", "location", "contact" } }), ct);
    }

    public async Task<bool> UpdateDepartmentAsync(int id, DepartmentWriteDTO request, int actorId, string? ip, CancellationToken ct = default)
    {
        var name = request.Name.Trim(); var normalized = Normalize(name);
        if (await repository.DepartmentNameExistsAsync(normalized, id, ct)) throw new InvalidOperationException("A department with that name already exists.");
        var entity = new Department { Name = name, NormalizedName = normalized, Description = request.Description?.Trim(), Location = request.Location?.Trim(), ContactNumber = request.ContactNumber?.Trim() };
        return await repository.UpdateDepartmentAsync(id, entity, Audit(actorId, "DepartmentUpdated", "Department", id.ToString(), ip, new { fields = new[] { "name", "description", "location", "contact" } }), ct);
    }

    public Task<bool> SetDepartmentActiveAsync(int id, bool active, int actorId, string? ip, CancellationToken ct = default) =>
        repository.SetDepartmentActiveAsync(id, active, Audit(actorId, active ? "DepartmentActivated" : "DepartmentDeactivated", "Department", id.ToString(), ip, new { active }), ct);

    public Task<AdminPageDTO<SpecialtyDTO>> GetSpecialtiesAsync(string? search, int? departmentId, bool? active, int page, int size, CancellationToken ct = default)
    { ValidatePage(page, size); return repository.GetSpecialtiesAsync(search, departmentId, active, page, size, ct); }

    public async Task<SpecialtyDTO> CreateSpecialtyAsync(SpecialtyWriteDTO request, int actorId, string? ip, CancellationToken ct = default)
    {
        if (!await repository.ActiveDepartmentExistsAsync(request.DepartmentId, ct)) throw new ArgumentException("Select an active department.");
        var name = request.Name.Trim(); var normalized = Normalize(name);
        if (await repository.SpecialtyNameExistsAsync(normalized, null, ct)) throw new InvalidOperationException("A specialty with that name already exists.");
        var entity = new Specialty { Name = name, NormalizedName = normalized, Description = request.Description?.Trim(), DepartmentId = request.DepartmentId, CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime };
        return await repository.CreateSpecialtyAsync(entity, Audit(actorId, "SpecialtyCreated", "Specialty", "pending", ip, new { request.DepartmentId }), ct);
    }

    public async Task<bool> UpdateSpecialtyAsync(int id, SpecialtyWriteDTO request, int actorId, string? ip, CancellationToken ct = default)
    {
        if (!await repository.ActiveDepartmentExistsAsync(request.DepartmentId, ct)) throw new ArgumentException("Select an active department.");
        var name = request.Name.Trim(); var normalized = Normalize(name);
        if (await repository.SpecialtyNameExistsAsync(normalized, id, ct)) throw new InvalidOperationException("A specialty with that name already exists.");
        var entity = new Specialty { Name = name, NormalizedName = normalized, Description = request.Description?.Trim(), DepartmentId = request.DepartmentId };
        return await repository.UpdateSpecialtyAsync(id, entity, Audit(actorId, "SpecialtyUpdated", "Specialty", id.ToString(), ip, new { request.DepartmentId }), ct);
    }

    public Task<bool> SetSpecialtyActiveAsync(int id, bool active, int actorId, string? ip, CancellationToken ct = default) =>
        repository.SetSpecialtyActiveAsync(id, active, Audit(actorId, active ? "SpecialtyActivated" : "SpecialtyDeactivated", "Specialty", id.ToString(), ip, new { active }), ct);

    public Task<AdminPageDTO<AdminPatientDTO>> GetPatientsAsync(string? search, bool? active, DateTime? from, DateTime? to, int page, int size, CancellationToken ct = default)
    { ValidatePage(page, size); if (from > to) throw new ArgumentException("Registration start date must be before end date."); return repository.GetPatientsAsync(search, active, from, to, page, size, ct); }
    public Task<AdminPatientDTO?> GetPatientAsync(int id, CancellationToken ct = default) => repository.GetPatientAsync(id, ct);

    public Task<bool> SetPatientActiveAsync(int id, bool active, int actorId, string? ip, CancellationToken ct = default) =>
        repository.SetPatientActiveAsync(id, active, Audit(actorId, active ? "PatientAccountActivated" : "PatientAccountDeactivated", "Patient", id.ToString(), ip, new { active }), ct);

    public Task<AdminPageDTO<AdminAppointmentDTO>> GetAppointmentsAsync(string? search, DateTime? from, DateTime? to, int? doctorId, int? patientId, int? departmentId, string? status, int page, int size, CancellationToken ct = default)
    { ValidatePage(page, size); if (from > to) throw new ArgumentException("Start date must be before end date."); return repository.GetAppointmentsAsync(search, from, to, doctorId, patientId, departmentId, status, page, size, ct); }

    public Task<bool> CancelAppointmentAsync(int id, string reason, int actorId, string? ip, CancellationToken ct = default) =>
        repository.CancelAppointmentAsync(id, reason, timeProvider.GetUtcNow().UtcDateTime,
            Audit(actorId, "AppointmentCancelledByAdmin", "Appointment", id.ToString(), ip, new { cancellationReasonRecorded = true }), ct);

    public Task<AdminPageDTO<AdminAuditDTO>> GetAuditLogsAsync(string? search, DateTime? from, DateTime? to, int page, int size, CancellationToken ct = default)
    { ValidatePage(page, size); if (from > to) throw new ArgumentException("Start date must be before end date."); return repository.GetAuditLogsAsync(search, from, to, page, size, ct); }

    private static Doctor MapDoctor(AdminDoctorWriteDTO request, string? specialty, string license) => new()
    {
        Name = request.FullName.Trim(), Specialty = specialty, SpecialtyId = request.SpecialtyId, DepartmentId = request.DepartmentId,
        PhoneNumber = request.PhoneNumber.Trim(), DateOfBirth = request.DateOfBirth?.Date, Gender = request.Gender?.Trim(), Address = request.Address?.Trim(),
        MedicalLicenseNumber = license, Qualifications = request.Qualifications.Trim(), YearsOfExperience = request.YearsOfExperience,
        ConsultationFee = request.ConsultationFee, Biography = request.Biography?.Trim(), EmploymentStatus = request.EmploymentStatus, IsActive = true,
        ProfileImagePath = request.ProfileImagePath?.Trim()
    };

    private AdminAuditLog Audit(int actorId, string action, string type, string id, string? ip, object metadata) => new()
    {
        ActorUserId = actorId, ActorRole = "Admin", Action = action, EntityType = type, EntityId = id,
        OccurredAtUtc = timeProvider.GetUtcNow().UtcDateTime, SafeMetadataJson = JsonSerializer.Serialize(metadata), IpAddress = ip
    };

    private static string Normalize(string value) => value.Trim().ToUpperInvariant();
    private static void ValidatePage(int page, int size) { if (page < 1 || size is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(page), "Page must be positive and page size must be between 1 and 100."); }
}
