using Hospital.Application.Services;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Hospital.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace Hospital.Tests;

public sealed class AdminCancellationTests
{
    [Fact]
    public async Task AdminCancellation_NotifiesThePatientWithTheReason()
    {
        await using var db = CreateDatabase();
        db.Patients.Add(new Patient { Id = 1, Name = "Mona Adel" });
        db.Doctors.Add(new Doctor { Id = 1, Name = "Dr. Aya Hassan" });
        db.Appointments.Add(new Appointment { Id = 7, PatientId = 1, DoctorId = 1, StartsAt = new DateTime(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc), Status = "Confirmed" });
        await db.SaveChangesAsync();

        Assert.True(await Service(db).CancelAppointmentAsync(7, "Consultant unavailable", 42, null));

        var notice = await db.PatientNotifications.SingleAsync();
        Assert.Equal(1, notice.PatientId);
        Assert.Equal("Appointment", notice.Kind);
        Assert.Contains("Consultant unavailable", notice.Message);
        Assert.Contains("Cairo", notice.Message);
    }

    [Fact]
    public async Task AdminCancellation_RefusesAnAppointmentThatAlreadyStarted()
    {
        await using var db = CreateDatabase();
        db.Patients.Add(new Patient { Id = 1, Name = "Mona Adel" });
        db.Doctors.Add(new Doctor { Id = 1, Name = "Dr. Aya Hassan" });
        db.Appointments.Add(new Appointment { Id = 8, PatientId = 1, DoctorId = 1, StartsAt = new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc), Status = "Confirmed" });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Service(db).CancelAppointmentAsync(8, "Too late", 42, null));
        Assert.Equal("Confirmed", (await db.Appointments.SingleAsync()).Status);
        Assert.Empty(db.PatientNotifications);
    }

    private static AdminService Service(HospitalDbContext db) => new(
        new AdminRepository(db), new PasswordHasher<User>(), new PasswordHasher<EmailVerification>(),
        new NoEmailSender(), new FixedClock(new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)));

    private static HospitalDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<HospitalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new HospitalDbContext(options);
    }

    private sealed class NoEmailSender : Hospital.Application.Abstractions.Services.IEmailSender
    {
        public Task SendVerificationCodeAsync(string email, string code, string purpose, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FixedClock(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }
}
