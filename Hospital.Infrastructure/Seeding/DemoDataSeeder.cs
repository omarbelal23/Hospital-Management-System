using System.Globalization;
using System.Text.Json;
using Hospital.Application;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hospital.DemoSeeder;

public sealed record DemoSeedResult(int Departments, int Specialties, int Doctors, int Patients, int Appointments, string? GeneratedPassword);

/// <summary>
/// Seeds the Cairo demo dataset described in demo-catalog.json: eight departments, sixteen specialties,
/// eight doctors, twelve patients and five weeks of appointments, with a working sign-in for every doctor
/// and patient. deploy/egyptian-demo-seed.sql is generated from the same catalogue, so local development
/// and the hosted demo show the same data.
/// </summary>
public static class DemoDataSeeder
{
    private const string CatalogResource = "Hospital.Infrastructure.Seeding.demo-catalog.json";
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private static readonly Lazy<DemoCatalog> Catalog = new(LoadCatalog);

    private static DemoCatalog LoadCatalog()
    {
        using var stream = typeof(DemoDataSeeder).Assembly.GetManifestResourceStream(CatalogResource)
            ?? throw new InvalidOperationException($"The demo catalogue resource {CatalogResource} is missing.");
        return JsonSerializer.Deserialize<DemoCatalog>(stream, Json)
            ?? throw new InvalidOperationException("The demo catalogue could not be read.");
    }

    public static async Task<DemoSeedResult> SeedAsync(HospitalDbContext db, IPasswordHasher<User> passwordHasher,
        CancellationToken ct = default, string? configuredPassword = null, string? configuredAdminEmail = null)
    {
        var catalog = Catalog.Value;
        var now = DateTime.UtcNow;
        var password = configuredPassword ?? Environment.GetEnvironmentVariable("MEDICORE_DEMO_PASSWORD") ?? catalog.Password;
        if (password.Length < 12 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw new InvalidOperationException("The demo password must be at least 12 characters and contain a letter and a number.");

        var departments = new Dictionary<string, Department>(StringComparer.OrdinalIgnoreCase);
        foreach (var seed in catalog.Departments)
        {
            var normalized = seed.Name.ToUpperInvariant();
            var department = await db.Departments.SingleOrDefaultAsync(x => x.NormalizedName == normalized, ct);
            if (department is null)
            {
                department = new Department
                {
                    Name = seed.Name, NormalizedName = normalized, Description = seed.Description,
                    Location = seed.Location, ContactNumber = seed.ContactNumber, IsActive = true
                };
                db.Departments.Add(department);
            }
            departments[seed.Name] = department;
        }
        await db.SaveChangesAsync(ct);

        var specialties = new Dictionary<string, Specialty>(StringComparer.OrdinalIgnoreCase);
        foreach (var seed in catalog.Specialties)
        {
            var normalized = seed.Name.ToUpperInvariant();
            var specialty = await db.Specialties.SingleOrDefaultAsync(x => x.NormalizedName == normalized, ct);
            if (specialty is null)
            {
                specialty = new Specialty
                {
                    Name = seed.Name, NormalizedName = normalized, Department = departments[seed.Department],
                    Description = $"Clinic in {seed.Department}.", IsActive = true
                };
                db.Specialties.Add(specialty);
            }
            specialties[seed.Name] = specialty;
        }
        await db.SaveChangesAsync(ct);

        var createdAnyAccount = false;
        async Task<User> GetOrCreateUserAsync(string email, string role)
        {
            var normalized = email.ToUpperInvariant();
            var existing = await db.Users.SingleOrDefaultAsync(x => x.NormalizedEmail == normalized, ct);
            if (existing is not null)
            {
                if (!string.Equals(existing.Role, role, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"The address {email} already belongs to a {existing.Role} account; refusing to change its role.");
                return existing;
            }
            var user = new User
            {
                Username = email, Email = email, NormalizedEmail = normalized, Role = role,
                EmailVerified = true, IsActive = true, CreatedAtUtc = now
            };
            user.HashedPassword = passwordHasher.HashPassword(user, password);
            db.Users.Add(user);
            createdAnyAccount = true;
            await db.SaveChangesAsync(ct);
            return user;
        }

        var doctors = new Dictionary<string, Doctor>(StringComparer.OrdinalIgnoreCase);
        foreach (var seed in catalog.Doctors)
        {
            var user = await GetOrCreateUserAsync(seed.Email, "Doctor");
            var doctor = await db.Doctors.SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
            if (doctor is null)
            {
                doctor = new Doctor { User = user };
                db.Doctors.Add(doctor);
            }
            doctor.Name = seed.Name;
            doctor.Specialty = seed.Specialty;
            doctor.SpecialtyInfo = specialties[seed.Specialty];
            doctor.Department = departments[seed.Department];
            doctor.DateOfBirth = BirthDate(seed.DateOfBirth);
            doctor.Gender = seed.Gender;
            doctor.PhoneNumber = seed.Phone;
            doctor.Address = seed.Address;
            doctor.MedicalLicenseNumber = seed.Licence;
            doctor.Qualifications = seed.Qualifications;
            doctor.YearsOfExperience = seed.Years;
            doctor.ConsultationFee = seed.Fee;
            doctor.Biography = seed.Biography;
            doctor.EmploymentStatus = seed.Employment;
            doctor.IsActive = true;
            doctors[seed.Email] = doctor;
        }
        await db.SaveChangesAsync(ct);

        foreach (var seed in catalog.Doctors)
        {
            var doctor = doctors[seed.Email];
            foreach (var window in seed.Availability)
            {
                if (await db.DoctorAvailabilities.AnyAsync(x => x.DoctorId == doctor.Id && x.DayOfWeek == window.DayOfWeek, ct)) continue;
                db.DoctorAvailabilities.Add(new DoctorAvailability
                {
                    DoctorId = doctor.Id, DayOfWeek = window.DayOfWeek,
                    StartsAtUtc = TimeOnly.ParseExact(window.StartsAt, "HH:mm", CultureInfo.InvariantCulture),
                    EndsAtUtc = TimeOnly.ParseExact(window.EndsAt, "HH:mm", CultureInfo.InvariantCulture)
                });
            }
        }
        await db.SaveChangesAsync(ct);

        var patients = new Dictionary<string, Patient>(StringComparer.OrdinalIgnoreCase);
        var today = ClinicTime.ClinicDate(now);
        foreach (var seed in catalog.Patients)
        {
            var user = await GetOrCreateUserAsync(seed.Email, "Patient");
            var patient = await db.Patients.SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
            if (patient is null)
            {
                patient = new Patient { User = user };
                db.Patients.Add(patient);
            }
            var birth = BirthDate(seed.DateOfBirth);
            patient.Name = seed.Name;
            patient.DateOfBirth = birth;
            patient.Age = AgeOn(today, birth);
            patient.Gender = seed.Gender;
            patient.Address = seed.Address;
            patient.PhoneNumber = seed.Phone;
            patient.EmergencyContact = seed.EmergencyContact;
            patient.BloodType = seed.BloodType;
            patient.Doctor = doctors[seed.PrimaryDoctor];
            patients[seed.Email] = patient;
        }
        await db.SaveChangesAsync(ct);

        foreach (var seed in catalog.Appointments)
        {
            var patient = patients[seed.Patient];
            var doctor = doctors[seed.Doctor];
            var date = today.AddDays(seed.Weekday - (int)today.DayOfWeek + seed.WeeksOffset * 7);
            var startsAt = ClinicTime.FromClinic(date.ToDateTime(TimeOnly.MinValue).AddMinutes(seed.ClinicMinute));
            var status = seed.Status == "auto" ? (startsAt <= now ? "Completed" : "Confirmed") : seed.Status;
            if (await db.Appointments.AnyAsync(x => x.PatientId == patient.Id && x.StartsAt == startsAt, ct)) continue;
            var clashes = await db.Appointments.AnyAsync(x => x.DoctorId == doctor.Id && x.StartsAt == startsAt
                && x.Status != "Cancelled" && x.Status != "Rejected" && x.Status != "Completed", ct);
            if (clashes) continue;
            db.Appointments.Add(new Appointment
            {
                PatientId = patient.Id, DoctorId = doctor.Id, StartsAt = startsAt, Status = status, Reason = seed.Reason,
                CancellationReason = seed.CancellationReason,
                CreatedAt = ClinicTime.FromClinic(today.AddDays(-seed.CreatedDaysAgo).ToDateTime(new TimeOnly(10, 0)))
            });
        }
        await db.SaveChangesAsync(ct);

        foreach (var seed in catalog.MedicalRecords)
        {
            var patient = patients[seed.Patient];
            if (await db.MedicalRecords.AnyAsync(x => x.PatientId == patient.Id, ct)) continue;
            db.MedicalRecords.Add(new MedicalRecord
            {
                PatientId = patient.Id, DoctorId = doctors[seed.Doctor].Id, RecordType = seed.RecordType,
                Description = seed.Description, Diagnosis = seed.Diagnosis, ClinicalNotes = seed.ClinicalNotes,
                TreatmentPlan = seed.TreatmentPlan, FollowUpRecommendation = seed.FollowUpRecommendation,
                RecordedAt = RecordedAt(today, seed.DaysAgo)
            });
        }
        foreach (var seed in catalog.ClinicalFacts)
        {
            var patient = patients[seed.Patient];
            if (await db.PatientClinicalFacts.AnyAsync(x => x.PatientId == patient.Id, ct)) continue;
            db.PatientClinicalFacts.Add(new PatientClinicalFact
            {
                PatientId = patient.Id, DoctorId = doctors[seed.Doctor].Id, Kind = seed.Kind,
                Name = seed.Name, Details = seed.Details, RecordedAtUtc = RecordedAt(today, seed.DaysAgo)
            });
        }
        foreach (var seed in catalog.VitalSigns)
        {
            var patient = patients[seed.Patient];
            if (await db.PatientVitalSigns.AnyAsync(x => x.PatientId == patient.Id, ct)) continue;
            db.PatientVitalSigns.Add(new PatientVitalSign
            {
                PatientId = patient.Id, DoctorId = doctors[seed.Doctor].Id, TemperatureCelsius = seed.TemperatureCelsius,
                PulseBpm = seed.PulseBpm, SystolicMmHg = seed.SystolicMmHg, DiastolicMmHg = seed.DiastolicMmHg,
                RespiratoryRate = seed.RespiratoryRate, WeightKg = seed.WeightKg, HeightCm = seed.HeightCm,
                OxygenSaturationPercent = seed.OxygenSaturationPercent, RecordedAtUtc = RecordedAt(today, seed.DaysAgo)
            });
        }
        foreach (var seed in catalog.Prescriptions)
        {
            var patient = patients[seed.Patient];
            if (await db.Prescriptions.AnyAsync(x => x.PatientId == patient.Id, ct)) continue;
            db.Prescriptions.Add(new Prescription
            {
                PatientId = patient.Id, DoctorId = doctors[seed.Doctor].Id, Medication = seed.Medication,
                Dosage = seed.Dosage, Frequency = seed.Frequency, Duration = seed.Duration,
                PrescribedAt = RecordedAt(today, seed.DaysAgo)
            });
        }
        foreach (var seed in catalog.LabResults)
        {
            var patient = patients[seed.Patient];
            if (await db.LabResults.AnyAsync(x => x.PatientId == patient.Id, ct)) continue;
            db.LabResults.Add(new LabResult
            {
                PatientId = patient.Id, DoctorId = doctors[seed.Doctor].Id, TestName = seed.TestName,
                ResultSummary = seed.ResultSummary, Status = seed.Status, ResultDate = RecordedAt(today, seed.DaysAgo)
            });
        }
        await db.SaveChangesAsync(ct);

        // The audit row is attributed to an admin that already exists. A local database has none, so one is
        // created there only; the hosted route (the .sql script) never adds an admin account.
        var admin = await db.Users.FirstOrDefaultAsync(x => x.Role == "Admin", ct);
        if (admin is null)
        {
            admin = await GetOrCreateUserAsync(string.IsNullOrWhiteSpace(configuredAdminEmail) ? "admin@medicore.example.test" : configuredAdminEmail.Trim(), "Admin");
            await db.SaveChangesAsync(ct);
        }
        if (!await db.AdminAuditLogs.AnyAsync(x => x.Action == "DemoDataSeeded" && x.EntityId == "medicore-egyptian-demo-v1", ct))
            db.AdminAuditLogs.Add(new AdminAuditLog
            {
                ActorUserId = admin.Id, ActorRole = "Admin", Action = "DemoDataSeeded", EntityType = "DemoDataset",
                EntityId = "medicore-egyptian-demo-v1", OccurredAtUtc = now,
                SafeMetadataJson = "{\"synthetic\":true,\"departments\":8,\"specialties\":16,\"doctors\":8,\"patients\":12,\"appointments\":60}"
            });
        await db.SaveChangesAsync(ct);

        return new DemoSeedResult(catalog.Departments.Count, catalog.Specialties.Count, catalog.Doctors.Count,
            catalog.Patients.Count, await db.Appointments.CountAsync(ct), createdAnyAccount ? password : null);
    }

    private static DateTime BirthDate(string value) =>
        DateTime.SpecifyKind(DateTime.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture), DateTimeKind.Utc);

    private static DateTime RecordedAt(DateOnly today, int daysAgo) =>
        ClinicTime.FromClinic(today.AddDays(-daysAgo).ToDateTime(new TimeOnly(10, 0)));

    private static int AgeOn(DateOnly today, DateTime birth)
    {
        var age = today.Year - birth.Year;
        return birth.Date.AddYears(age) > today.ToDateTime(TimeOnly.MinValue) ? age - 1 : age;
    }

    private sealed record DemoCatalog(string Password, string Domain, List<DemoDepartment> Departments,
        List<DemoSpecialty> Specialties, List<DemoDoctor> Doctors, List<DemoPatient> Patients,
        List<DemoAppointment> Appointments, List<DemoRecord> MedicalRecords, List<DemoFact> ClinicalFacts,
        List<DemoVital> VitalSigns, List<DemoPrescription> Prescriptions, List<DemoLab> LabResults);
    private sealed record DemoDepartment(string Name, string Description, string Location, string ContactNumber);
    private sealed record DemoSpecialty(string Name, string Department);
    private sealed record DemoAvailability(int DayOfWeek, string StartsAt, string EndsAt);
    private sealed record DemoDoctor(string Email, string Name, string Department, string Specialty, string Gender,
        string DateOfBirth, string Phone, string Address, string Licence, string Qualifications, int Years, decimal Fee,
        string Biography, string Employment, List<DemoAvailability> Availability, List<string> Reasons);
    private sealed record DemoPatient(string Email, string Name, string Gender, string DateOfBirth, string Phone,
        string Address, string EmergencyContact, string BloodType, string PrimaryDoctor);
    private sealed record DemoAppointment(string Doctor, string Patient, int WeeksOffset, int Weekday, int ClinicMinute,
        string Status, string Reason, string? CancellationReason, int CreatedDaysAgo);
    private sealed record DemoRecord(string Patient, string Doctor, string RecordType, string Description, string Diagnosis,
        string ClinicalNotes, string TreatmentPlan, string FollowUpRecommendation, int DaysAgo);
    private sealed record DemoFact(string Patient, string Doctor, string Kind, string Name, string Details, int DaysAgo);
    private sealed record DemoVital(string Patient, string Doctor, decimal TemperatureCelsius, int PulseBpm, int SystolicMmHg,
        int DiastolicMmHg, int RespiratoryRate, decimal WeightKg, decimal HeightCm, int OxygenSaturationPercent, int DaysAgo);
    private sealed record DemoPrescription(string Patient, string Doctor, string Medication, string Dosage, string Frequency, string Duration, int DaysAgo);
    private sealed record DemoLab(string Patient, string Doctor, string TestName, string ResultSummary, string Status, int DaysAgo);
}
