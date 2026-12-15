using Hospital.Application.Services;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Hospital.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace Hospital.Tests;

public sealed class DoctorDirectoryAndChartTests
{
    [Fact]
    public async Task PatientDirectory_HidesDeactivatedDoctorsAndShowsTheLinkedSpecialty()
    {
        await using var db = CreateDatabase();
        db.Departments.Add(new Department { Id = 1, Name = "Internal Medicine", NormalizedName = "INTERNAL MEDICINE", IsActive = true });
        db.Specialties.Add(new Specialty { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", DepartmentId = 1, IsActive = true });
        db.Users.AddRange(
            new User { Id = 1, Username = "active@example.test", Email = "active@example.test", Role = "Doctor", IsActive = true },
            new User { Id = 2, Username = "gone@example.test", Email = "gone@example.test", Role = "Doctor", IsActive = false });
        db.Doctors.AddRange(
            new Doctor { Id = 1, UserId = 1, Name = "Dr. Aya Hassan", DepartmentId = 1, SpecialtyId = 1, IsActive = true },
            new Doctor { Id = 2, UserId = 2, Name = "Dr. Gone", DepartmentId = 1, SpecialtyId = 1, IsActive = false });
        await db.SaveChangesAsync();
        var service = new PatientPortalService(new PatientPortalRepository(db));

        var doctors = await service.GetDoctorsAsync(null);

        var only = Assert.Single(doctors);
        Assert.Equal("Dr. Aya Hassan", only.Name);
        Assert.Equal("Cardiology", only.Specialty);
    }

    [Fact]
    public async Task PatientChart_IsOnlyAvailableForTheDoctorsOwnPatients()
    {
        await using var db = CreateDatabase();
        db.Users.AddRange(
            new User { Id = 1, Username = "doc@example.test", Email = "doc@example.test", Role = "Doctor", IsActive = true },
            new User { Id = 2, Username = "other@example.test", Email = "other@example.test", Role = "Doctor", IsActive = true });
        db.Doctors.AddRange(
            new Doctor { Id = 1, UserId = 1, Name = "Dr. Aya Hassan", IsActive = true },
            new Doctor { Id = 2, UserId = 2, Name = "Dr. Other", IsActive = true });
        db.Patients.AddRange(
            new Patient { Id = 1, DoctorId = 1, Name = "Mona Adel", Age = 34, Gender = "Female", BloodType = "A+" },
            new Patient { Id = 2, DoctorId = 2, Name = "Not Mine", Age = 40, Gender = "Male" });
        db.MedicalRecords.Add(new MedicalRecord { PatientId = 1, DoctorId = 1, RecordType = "Visit", Description = "Follow-up" });
        db.Prescriptions.Add(new Prescription { PatientId = 1, DoctorId = 1, Medication = "Amlodipine", Dosage = "5 mg", Frequency = "Once daily", Duration = "30 days" });
        await db.SaveChangesAsync();
        var service = new PatientPortalService(new PatientPortalRepository(db));

        var chart = await service.GetPatientChartAsync(1, 1);
        var forbidden = await service.GetPatientChartAsync(1, 2);

        Assert.NotNull(chart);
        Assert.Equal("Mona Adel", chart!.Name);
        Assert.Equal("A+", chart.BloodType);
        Assert.Single(chart.MedicalHistory);
        Assert.Single(chart.Prescriptions);
        Assert.Null(forbidden);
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
