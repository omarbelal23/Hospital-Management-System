using Hospital.Application;
using Hospital.Application.Services;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Hospital.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace Hospital.Tests;

public sealed class ClinicTimeTests
{
    [Fact]
    public void ClinicTime_UsesEgyptsOffsetForWinterAndSummer()
    {
        // Cairo is UTC+2 in winter and UTC+3 while daylight saving is in effect.
        Assert.Equal(new DateTime(2026, 12, 16, 7, 0, 0), ClinicTime.FromClinic(new DateTime(2026, 12, 16, 9, 0, 0)));
        Assert.Equal(new DateTime(2026, 7, 1, 6, 0, 0), ClinicTime.FromClinic(new DateTime(2026, 7, 1, 9, 0, 0)));
        Assert.Equal(new DateTime(2026, 12, 16, 9, 0, 0), ClinicTime.ToClinic(new DateTime(2026, 12, 16, 7, 0, 0)));
    }

    [Fact]
    public async Task AvailableSlots_AreOfferedOnTheClinicClock()
    {
        await using var db = CreateDatabase();
        var monday = new DateOnly(2026, 12, 21); // Monday
        db.Users.Add(new User { Id = 1, Username = "doc@example.test", Email = "doc@example.test", Role = "Doctor", IsActive = true });
        db.Doctors.Add(new Doctor { Id = 1, UserId = 1, Name = "Dr. Aya Hassan", IsActive = true });
        db.DoctorAvailabilities.Add(new DoctorAvailability { DoctorId = 1, DayOfWeek = (int)DayOfWeek.Monday, StartsAtUtc = new TimeOnly(9, 0), EndsAtUtc = new TimeOnly(17, 0) });
        await db.SaveChangesAsync();
        var service = new PatientPortalService(new PatientPortalRepository(db));

        var slots = await service.GetAvailableSlotsAsync(1, monday);

        Assert.NotEmpty(slots);
        // 09:00 in Cairo during winter is 07:00 UTC.
        Assert.Equal(new DateTime(2026, 12, 21, 7, 0, 0, DateTimeKind.Utc), slots[0].StartsAtUtc);
        // The last 30-minute slot starts at 16:30 Cairo, i.e. 14:30 UTC.
        Assert.Equal(new DateTime(2026, 12, 21, 14, 30, 0, DateTimeKind.Utc), slots[^1].StartsAtUtc);
        Assert.Equal(16, slots.Count);
    }

    private static HospitalDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<HospitalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new HospitalDbContext(options);
    }
}
