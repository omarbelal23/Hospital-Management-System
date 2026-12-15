using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Hospital.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hospital.Tests;

/// <summary>
/// The admin doctors list runs on SQL Server. These tests execute the same query on a
/// relational provider (SQLite) so a LINQ expression that only fails at translation
/// time fails here too, instead of only on the live site.
/// </summary>
public sealed class AdminDoctorsQueryTests
{
    [Fact]
    public async Task DoctorsList_ReturnsPagedDoctorsWithSpecialtyAndDepartment()
    {
        await using var db = CreateDatabase();
        Seed(db);
        await db.SaveChangesAsync();
        var repository = new AdminRepository(db);

        var page = await repository.GetDoctorsAsync(null, null, null, null, 1, 20);

        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal("Dr. Aya Hassan", page.Items[0].FullName);
        Assert.Equal("Cardiology", page.Items[0].SpecialtyName);
        Assert.Equal("Internal Medicine", page.Items[0].DepartmentName);
    }

    [Fact]
    public async Task DoctorsList_SearchesAndFiltersWithoutBreakingTranslation()
    {
        await using var db = CreateDatabase();
        Seed(db);
        await db.SaveChangesAsync();
        var repository = new AdminRepository(db);

        var byName = await repository.GetDoctorsAsync("Mina", null, null, null, 1, 20);
        var byLicense = await repository.GetDoctorsAsync("LIC-1", null, null, null, 1, 20);
        var bySpecialty = await repository.GetDoctorsAsync(null, null, 1, true, 1, 20);
        var deactivated = await repository.GetDoctorsAsync(null, null, null, false, 1, 20);
        var page = await repository.GetDoctorsAsync(null, null, null, null, 2, 1);

        Assert.Equal("Dr. Mina Samir", Assert.Single(byName.Items).FullName);
        Assert.Equal("Dr. Aya Hassan", Assert.Single(byLicense.Items).FullName);
        Assert.Equal(2, bySpecialty.TotalCount);
        Assert.Empty(deactivated.Items);
        Assert.Equal(1, page.TotalCount is 2 ? 1 : 0);
        Assert.Equal("Dr. Mina Samir", Assert.Single(page.Items).FullName);
    }

    [Fact]
    public async Task EditingADoctor_KeepsTheSpecialtyOnTheProfile()
    {
        await using var db = CreateDatabase();
        Seed(db);
        await db.SaveChangesAsync();
        var repository = new AdminRepository(db);
        var request = new Hospital.Application.Dtos.AdminDoctorWriteDTO
        {
            FullName = "Dr. Aya Hassan", Email = "aya@example.test", EmploymentStatus = "Full-time",
            PhoneNumber = "+20 100 000 0000", MedicalLicenseNumber = "LIC-1", Qualifications = "MBBCh, MD",
            DepartmentId = 1, SpecialtyId = 1, YearsOfExperience = 8, ConsultationFee = 300
        };

        Assert.True(await repository.UpdateDoctorAsync(1, request, new AdminAuditLog { Action = "DoctorUpdated", EntityType = "Doctor", EntityId = "1", ActorRole = "Admin", ActorUserId = 1 }, default));

        var doctor = await db.Doctors.SingleAsync(d => d.Id == 1);
        Assert.Equal(1, doctor.SpecialtyId);
        Assert.Equal("Cardiology", doctor.Specialty);
        var profile = await repository.GetDoctorAsync(1);
        Assert.Equal("Cardiology", profile!.SpecialtyName);
    }

    private static void Seed(HospitalDbContext db)
    {
        db.Departments.Add(new Department { Id = 1, Name = "Internal Medicine", NormalizedName = "INTERNAL MEDICINE", IsActive = true });
        db.Specialties.Add(new Specialty { Id = 1, Name = "Cardiology", NormalizedName = "CARDIOLOGY", DepartmentId = 1, IsActive = true });
        db.Users.AddRange(
            new User { Id = 1, Username = "aya@example.test", Email = "aya@example.test", Role = "Doctor", IsActive = true },
            new User { Id = 2, Username = "mina@example.test", Email = "mina@example.test", Role = "Doctor", IsActive = true });
        db.Doctors.AddRange(
            new Doctor { Id = 1, UserId = 1, Name = "Dr. Aya Hassan", DepartmentId = 1, SpecialtyId = 1, MedicalLicenseNumber = "LIC-1", Qualifications = "MBBCh", IsActive = true },
            new Doctor { Id = 2, UserId = 2, Name = "Dr. Mina Samir", DepartmentId = 1, SpecialtyId = 1, MedicalLicenseNumber = "LIC-2", Qualifications = "MBBCh", IsActive = true });
    }

    private static HospitalDbContext CreateDatabase()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<HospitalDbContext>().UseSqlite(connection).Options;
        var db = new HospitalDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }
}
