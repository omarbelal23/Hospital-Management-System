using Hospital.Application;
using Hospital.DemoSeeder;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hospital.Tests;

public sealed class DemoDataTests
{
    [Fact]
    public void DemoDatabaseGuard_RejectsProductionRemoteAndUnconfirmedResetTargets()
    {
        const string local = "Server=localhost\\SQLEXPRESS;Database=MediCoreDemo_tests;Integrated Security=True;TrustServerCertificate=True";
        const string remote = "Server=production.example.com;Database=MediCoreDemo_live;Integrated Security=True;TrustServerCertificate=True";
        Assert.Throws<InvalidOperationException>(() => DemoDatabaseGuard.Validate("Production", local, false, false));
        Assert.Throws<InvalidOperationException>(() => DemoDatabaseGuard.Validate("Development", remote, false, false));
        Assert.Throws<InvalidOperationException>(() => DemoDatabaseGuard.Validate("Development", "Server=localhost;Database=HospitalDB;Integrated Security=True", false, false));
        Assert.Throws<InvalidOperationException>(() => DemoDatabaseGuard.Validate("Development", local, true, false));
        Assert.Equal("MediCoreDemo_tests", DemoDatabaseGuard.Validate("Development", local, false, false).InitialCatalog);
        Assert.Equal("MediCoreDemo_tests", DemoDatabaseGuard.Validate("Development", local, true, true).InitialCatalog);
    }

    [Fact]
    public async Task DemoSeed_SeedsTheCairoCatalogue_WithWorkingLogins_AndIsIdempotent()
    {
        var options = new DbContextOptionsBuilder<HospitalDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HospitalDbContext(options);
        var hasher = new PasswordHasher<User>();

        var first = await DemoDataSeeder.SeedAsync(db, hasher);
        var usersAfterFirstRun = await db.Users.CountAsync();
        var second = await DemoDataSeeder.SeedAsync(db, hasher);

        Assert.Equal(8, first.Departments);
        Assert.Equal(16, first.Specialties);
        Assert.Equal(8, first.Doctors);
        Assert.Equal(12, first.Patients);
        Assert.Equal(60, first.Appointments);
        Assert.NotNull(first.GeneratedPassword);
        Assert.Null(second.GeneratedPassword);
        Assert.Equal(usersAfterFirstRun, await db.Users.CountAsync());
        Assert.Equal(20, await db.Users.CountAsync(x => x.Role == "Doctor" || x.Role == "Patient"));
        Assert.Equal(38, await db.DoctorAvailabilities.CountAsync());
        Assert.Equal(12, await db.MedicalRecords.CountAsync());
        Assert.Equal(24, await db.PatientClinicalFacts.CountAsync());
        Assert.Equal(12, await db.PatientVitalSigns.CountAsync());
        Assert.Equal(11, await db.Prescriptions.CountAsync());
        Assert.Equal(11, await db.LabResults.CountAsync());

        // Every seeded doctor and patient can sign in with the stated demo password.
        var seeded = await db.Users.Where(x => x.Role == "Doctor" || x.Role == "Patient").ToListAsync();
        Assert.All(seeded, user => Assert.NotEqual(PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(user, user.HashedPassword, first.GeneratedPassword!)));

        // Every appointment falls on a day its doctor actually works, on the clinic clock.
        var availability = await db.DoctorAvailabilities.ToListAsync();
        var appointments = await db.Appointments.ToListAsync();
        foreach (var appointment in appointments)
        {
            var clinicDate = ClinicTime.ClinicDate(appointment.StartsAt);
            Assert.Contains(availability, x => x.DoctorId == appointment.DoctorId && x.DayOfWeek == (int)clinicDate.DayOfWeek);
        }

        // Nobody is booked twice at the same instant while the appointment is still live.
        var live = appointments.Where(x => x.Status is "Pending" or "Confirmed").ToList();
        Assert.Equal(live.Count, live.Select(x => (x.DoctorId, x.StartsAt)).Distinct().Count());
        Assert.Equal(live.Count, live.Select(x => (x.PatientId, x.StartsAt)).Distinct().Count());
        Assert.Contains(appointments, x => x.Status == "Completed");
        Assert.Contains(appointments, x => x.Status is "Pending" or "Confirmed");
    }
}
