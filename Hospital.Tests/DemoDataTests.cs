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
    public async Task DemoSeed_IsSyntheticConnectedAndIdempotent()
    {
        var options = new DbContextOptionsBuilder<HospitalDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HospitalDbContext(options);
        var hasher = new PasswordHasher<User>();

        var first = await DemoDataSeeder.SeedAsync(db, hasher);
        var doctorPasswords = await db.Users.Where(x => x.Role == "Doctor").Select(x => x.HashedPassword).ToListAsync();
        var patientPasswords = await db.Users.Where(x => x.Role == "Patient").Select(x => x.HashedPassword).ToListAsync();
        var originalCount = await db.Users.CountAsync();
        var second = await DemoDataSeeder.SeedAsync(db, hasher);

        Assert.Equal(10, first.Departments);
        Assert.Equal(10, first.Specialties);
        Assert.Equal(10, first.Doctors);
        Assert.Equal(40, first.Patients);
        Assert.Equal(40, first.Appointments);
        Assert.NotNull(first.GeneratedPassword);
        Assert.Null(second.GeneratedPassword);
        Assert.Equal(originalCount, await db.Users.CountAsync());
        Assert.Equal(10, doctorPasswords.Distinct().Count());
        Assert.All(doctorPasswords.Concat(patientPasswords), hash => Assert.NotEqual(first.GeneratedPassword, hash));
        Assert.Equal(40, await db.MedicalRecords.CountAsync());
        Assert.Equal(80, await db.PatientClinicalFacts.CountAsync());
        Assert.Equal(40, await db.PatientVitalSigns.CountAsync());
        Assert.Equal(20, await db.Prescriptions.CountAsync());
        Assert.Equal(14, await db.LabResults.CountAsync());
        Assert.Equal(50, await db.DoctorAvailabilities.CountAsync());
        Assert.Contains(await db.Users.Select(x => x.Email).ToListAsync(), email => email == "admin@medicore.example.test");
        Assert.All(await db.Patients.Include(x => x.User).ToListAsync(), patient => Assert.Equal("Patient", patient.User!.Role));
        Assert.All(await db.Appointments.ToListAsync(), appointment =>
        {
            Assert.True(appointment.PatientId > 0);
            Assert.True(appointment.DoctorId > 0);
            Assert.Contains(appointment.Status, new[] { "Pending", "Confirmed", "Completed", "Cancelled" });
        });
    }
}
