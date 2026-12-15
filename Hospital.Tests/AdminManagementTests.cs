using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Hospital.Application.Services;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Hospital.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace Hospital.Tests;

public sealed class AdminManagementTests
{
    [Fact]
    public async Task DoctorCreation_HashesSetupPasswordAndInvitationCode_AndAuditsSafely()
    {
        await using var db = CreateDatabase();
        db.Departments.Add(new Department { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", IsActive = true });
        db.Specialties.Add(new Specialty { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", DepartmentId = 1, IsActive = true });
        await db.SaveChangesAsync();
        var email = new RecordingEmailSender();
        var service = CreateService(db, email);

        var created = await service.CreateDoctorAsync(ValidDoctor(), actorId: 42, ip: "127.0.0.1");

        Assert.True(created.InvitationSent);
        var user = await db.Users.SingleAsync();
        Assert.Equal("Doctor", user.Role);
        Assert.False(user.EmailVerified);
        Assert.NotEqual(email.Code, user.HashedPassword);
        Assert.StartsWith("AQAAAA", user.HashedPassword);
        var challenge = await db.EmailVerifications.SingleAsync();
        Assert.NotEqual(email.Code, challenge.CodeHash);
        Assert.Equal("Full-time", created.Doctor.EmploymentStatus);
        var audit = await db.AdminAuditLogs.SingleAsync();
        Assert.Equal(42, audit.ActorUserId);
        Assert.DoesNotContain(email.Code!, audit.SafeMetadataJson ?? string.Empty);
    }

    [Fact]
    public async Task DoctorInvitation_ActivatesAccountWithNewHashedPassword_AndAllowsEmailLogin()
    {
        await using var db = CreateDatabase();
        db.Departments.Add(new Department { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", IsActive = true });
        db.Specialties.Add(new Specialty { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", DepartmentId = 1, IsActive = true });
        await db.SaveChangesAsync();
        var email = new RecordingEmailSender();
        var admin = CreateService(db, email);
        var created = await admin.CreateDoctorAsync(ValidDoctor(), 42, null);
        var user = await db.Users.SingleAsync();
        var oldInvitationHash = user.HashedPassword;
        var passwordHasher = new PasswordHasher<User>();
        var auth = new UserService(new UserRepository(db), passwordHasher, new PasswordHasher<EmailVerification>(),
            new FixedJwtTokenService(), email, new PasswordResetTicketService("test-signing-key-for-password-reset-tickets", TimeProvider.System), TimeProvider.System);

        Assert.Null(await auth.LoginAsync("doctor@example.test", "TemporarySetup123"));
        var activation = await auth.ActivateDoctorAsync("doctor@example.test", email.Code!, "SecureDoctor12345");
        Assert.True(activation.Succeeded);
        Assert.NotEqual(oldInvitationHash, user.HashedPassword);
        Assert.Equal(PasswordVerificationResult.Success, passwordHasher.VerifyHashedPassword(user, user.HashedPassword, "SecureDoctor12345"));
        Assert.True(user.EmailVerified);
        Assert.True((await db.EmailVerifications.SingleAsync()).ConsumedAtUtc.HasValue);
        Assert.Equal("token", await auth.LoginAsync("DOCTOR@example.test", "SecureDoctor12345"));
        Assert.False((await auth.ActivateDoctorAsync("doctor@example.test", email.Code!, "SecureDoctor12345")).Succeeded);
        Assert.NotEqual(0, created.Doctor.Id);
    }

    [Fact]
    public async Task DoctorInvitation_UsesTwentyFourHourExpiryAndSixtySecondResendCooldown()
    {
        await using var db = CreateDatabase();
        db.Departments.Add(new Department { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", IsActive = true });
        db.Specialties.Add(new Specialty { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", DepartmentId = 1, IsActive = true });
        await db.SaveChangesAsync();
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
        var email = new RecordingEmailSender();
        var service = CreateService(db, email, clock);

        var created = await service.CreateDoctorAsync(ValidDoctor(), 42, null);
        var initialChallenge = await db.EmailVerifications.SingleAsync();
        Assert.Equal(clock.GetUtcNow().UtcDateTime.AddHours(24), initialChallenge.ExpiresAtUtc);
        Assert.Equal("doctor-invitation", email.Purpose);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ResendDoctorInvitationAsync(created.Doctor.Id, 42, null));

        clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True(await service.ResendDoctorInvitationAsync(created.Doctor.Id, 42, null));
        var latestChallenge = await db.EmailVerifications.OrderByDescending(c => c.Id).FirstAsync();
        Assert.Equal(clock.GetUtcNow().UtcDateTime.AddHours(24), latestChallenge.ExpiresAtUtc);

        clock.Advance(TimeSpan.FromHours(24));
        var auth = new UserService(new UserRepository(db), new PasswordHasher<User>(), new PasswordHasher<EmailVerification>(),
            new FixedJwtTokenService(), email, new PasswordResetTicketService("test-signing-key-for-password-reset-tickets", clock), clock);
        Assert.False((await auth.ActivateDoctorAsync("doctor@example.test", email.Code!, "SecureDoctor12345")).Succeeded);
        Assert.False((await db.Users.SingleAsync()).EmailVerified);
    }

    [Fact]
    public async Task DoctorCreation_ProviderFailureLeavesInvitationPendingForResend()
    {
        await using var db = CreateDatabase();
        db.Departments.Add(new Department { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", IsActive = true });
        db.Specialties.Add(new Specialty { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", DepartmentId = 1, IsActive = true });
        await db.SaveChangesAsync();
        var email = new RecordingEmailSender { ShouldFail = true };
        var service = CreateService(db, email);

        var created = await service.CreateDoctorAsync(ValidDoctor(), 42, null);

        Assert.False(created.InvitationSent);
        Assert.Equal("PendingDelivery", created.InvitationStatus);
        Assert.Single(await db.Doctors.ToListAsync());
        Assert.False((await db.Users.SingleAsync()).EmailVerified);
        Assert.NotEqual(email.Code, (await db.EmailVerifications.SingleAsync()).CodeHash);
    }

    [Fact]
    public async Task DoctorCreation_RejectsDuplicateEmailAndMedicalLicense()
    {
        await using var db = CreateDatabase();
        db.Departments.Add(new Department { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", IsActive = true });
        db.Specialties.Add(new Specialty { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", DepartmentId = 1, IsActive = true });
        await db.SaveChangesAsync();
        var service = CreateService(db, new RecordingEmailSender());
        await service.CreateDoctorAsync(ValidDoctor(), 42, null);

        var duplicateEmail = ValidDoctor();
        duplicateEmail.MedicalLicenseNumber = "LIC-00002";
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateDoctorAsync(duplicateEmail, 42, null));
        var duplicateLicense = ValidDoctor();
        duplicateLicense.Email = "another.doctor@example.test";
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateDoctorAsync(duplicateLicense, 42, null));
        Assert.Single(await db.Doctors.ToListAsync());
    }

    [Fact]
    public async Task DepartmentNames_AreCaseAndWhitespaceNormalized_AndChangesAreAudited()
    {
        await using var db = CreateDatabase();
        var service = CreateService(db, new RecordingEmailSender());
        var created = await service.CreateDepartmentAsync(new DepartmentWriteDTO { Name = "  Emergency  ", Description = "Urgent care" }, 9, null);

        Assert.Equal("Emergency", created.Name);
        Assert.Equal("EMERGENCY", (await db.Departments.SingleAsync()).NormalizedName);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateDepartmentAsync(new DepartmentWriteDTO { Name = "emergency" }, 9, null));
        Assert.Single(await db.AdminAuditLogs.ToListAsync());
    }

    [Fact]
    public async Task PatientDirectory_IsPaginatedAndProjectsOnlySafeProfileDto()
    {
        await using var db = CreateDatabase();
        db.Users.AddRange(
            new User { Id = 1, Username = "one", Email = "one@example.test", HashedPassword = "secret-hash-one", Role = "Patient" },
            new User { Id = 2, Username = "two", Email = "two@example.test", HashedPassword = "secret-hash-two", Role = "Patient" });
        db.Patients.AddRange(new Patient { Id = 1, Name = "Patient One", UserId = 1 }, new Patient { Id = 2, Name = "Patient Two", UserId = 2 });
        await db.SaveChangesAsync();
        var page = await CreateService(db, new RecordingEmailSender()).GetPatientsAsync("Patient", null, null, null, 1, 1);

        Assert.Single(page.Items);
        Assert.Equal(2, page.TotalCount);
        Assert.DoesNotContain(typeof(AdminPatientDTO).GetProperties(), property => property.Name.Contains("Password", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(typeof(AdminPatientDTO).GetProperties(), property => property.Name.Contains("Token", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AdminCancellation_PreservesAppointmentAndWritesReasonAndAudit()
    {
        await using var db = CreateDatabase();
        db.Patients.Add(new Patient { Id = 1, Name = "Patient" });
        db.Doctors.Add(new Doctor { Id = 1, Name = "Doctor" });
        db.Appointments.Add(new Appointment { Id = 7, PatientId = 1, DoctorId = 1, StartsAt = DateTime.UtcNow.AddDays(1), Status = "Pending" });
        await db.SaveChangesAsync();
        var service = CreateService(db, new RecordingEmailSender());

        Assert.True(await service.CancelAppointmentAsync(7, "Staffing conflict", 42, null));
        var appointment = await db.Appointments.SingleAsync();
        Assert.Equal("Cancelled", appointment.Status);
        Assert.Equal("Staffing conflict", appointment.CancellationReason);
        var audit = await db.AdminAuditLogs.SingleAsync();
        Assert.Equal("AppointmentCancelledByAdmin", audit.Action);
        Assert.Contains("cancellationReasonRecorded", audit.SafeMetadataJson);
        Assert.DoesNotContain("Staffing conflict", audit.SafeMetadataJson);
    }

    private static HospitalDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<HospitalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new HospitalDbContext(options);
    }

    private static AdminService CreateService(HospitalDbContext db, IEmailSender email, TimeProvider? clock = null) => new(
        new AdminRepository(db), new PasswordHasher<User>(), new PasswordHasher<EmailVerification>(), email, clock ?? TimeProvider.System);

    private static AdminDoctorWriteDTO ValidDoctor() => new()
    {
        FullName = "Dr. Example", Email = "doctor@example.test", PhoneNumber = "+12025550123", MedicalLicenseNumber = "LIC-00001",
        Qualifications = "MD", DepartmentId = 1, SpecialtyId = 1, EmploymentStatus = "Full-time"
    };

    private sealed class RecordingEmailSender : IEmailSender
    {
        public string? Code { get; private set; }
        public string? Purpose { get; private set; }
        public bool ShouldFail { get; init; }
        public Task SendVerificationCodeAsync(string email, string code, string purpose, CancellationToken ct = default)
        {
            Code = code;
            Purpose = purpose;
            return ShouldFail
                ? Task.FromException(new EmailProviderUnavailableException("test provider unavailable"))
                : Task.CompletedTask;
        }
    }

    private sealed class ManualTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan duration) => _now += duration;
    }

    private sealed class FixedJwtTokenService : IJwtTokenService
    {
        public string CreateToken(User user) => "token";
    }
}
