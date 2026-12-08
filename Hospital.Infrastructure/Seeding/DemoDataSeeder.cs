using System.Security.Cryptography;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hospital.DemoSeeder;

public sealed record DemoSeedResult(int Departments, int Specialties, int Doctors, int Patients, int Appointments, string? GeneratedPassword);

public static class DemoDataSeeder
{
    private static readonly (string Name, string Specialty)[] DepartmentCatalog =
    [
        ("Cardiology", "Cardiology"), ("Pediatrics", "Pediatrics"), ("Neurology", "Neurology"),
        ("Orthopedics", "Orthopedic Surgery"), ("Dermatology", "Dermatology"), ("Internal Medicine", "Internal Medicine"),
        ("General Surgery", "General Surgery"), ("Ophthalmology", "Ophthalmology"), ("ENT", "Otolaryngology"),
        ("Emergency Medicine", "Emergency Medicine")
    ];

    private static readonly (string Given, string Family)[] DoctorNames =
    [ ("Avery", "Morgan"), ("Riley", "Chen"), ("Jordan", "Patel"), ("Casey", "Rivera"), ("Taylor", "Brooks"),
      ("Quinn", "Bennett"), ("Drew", "Kim"), ("Alex", "Foster"), ("Cameron", "Reed"), ("Skyler", "Hayes") ];

    private static readonly (string Given, string Family)[] PatientNames =
    [ ("Morgan", "Ellis"), ("Jamie", "Rowan"), ("Robin", "Avery"), ("Sam", "Hollis"), ("Devon", "Blake"),
      ("Reese", "Carter"), ("Emery", "Quinn"), ("Finley", "Parker"), ("Kendall", "Sage"), ("Micah", "Lane"),
      ("Arden", "Taylor"), ("Remy", "Brooks"), ("Noah", "Ellis"), ("Mila", "Stone"), ("Elliot", "Wren"),
      ("Harper", "Reese"), ("Sasha", "Vale"), ("River", "James"), ("Ari", "Monroe"), ("Lennon", "Gray"),
      ("Peyton", "Wells"), ("Shiloh", "Dean"), ("Rowan", "Frost"), ("Bailey", "North"), ("Eden", "Hayes"),
      ("Alden", "Hart"), ("Indigo", "Park"), ("Marley", "Kent"), ("Sloane", "Bell"), ("Tatum", "West"),
      ("Aspen", "Page"), ("Ellis", "Dale"), ("Cleo", "Moss"), ("Jules", "King"), ("Luca", "Woods"),
      ("Remi", "Shaw"), ("Nico", "Drew"), ("Sage", "Miller"), ("Avery", "Cole"), ("Kai", "Reid") ];

    private static readonly string[] Allergies = ["Penicillin", "Latex", "Peanuts", "No known allergies"];
    private static readonly string[] BloodTypes = ["A+", "O+", "B+", "AB+", "A-", "O-"];

    public static async Task<DemoSeedResult> SeedAsync(HospitalDbContext db, IPasswordHasher<User> passwordHasher, CancellationToken ct = default, string? configuredPassword = null, string? configuredAdminEmail = null)
    {
        var now = DateTime.UtcNow;
        var departments = new List<Department>();
        foreach (var (name, _) in DepartmentCatalog)
        {
            var normalized = name.ToUpperInvariant();
            var department = await db.Departments.SingleOrDefaultAsync(x => x.NormalizedName == normalized, ct);
            if (department is null)
            {
                department = new Department { Name = name, NormalizedName = normalized, Description = $"Synthetic MediCore demo department: {name}.", Location = "Demo Wing", ContactNumber = "+1-202-555-0100", IsActive = true };
                db.Departments.Add(department);
            }
            departments.Add(department);
        }
        await db.SaveChangesAsync(ct);

        var specialties = new List<Specialty>();
        for (var i = 0; i < DepartmentCatalog.Length; i++)
        {
            var (_, specialtyName) = DepartmentCatalog[i];
            var normalized = specialtyName.ToUpperInvariant();
            var specialty = await db.Specialties.SingleOrDefaultAsync(x => x.NormalizedName == normalized, ct);
            if (specialty is null)
            {
                specialty = new Specialty { Name = specialtyName, NormalizedName = normalized, Description = $"Synthetic {specialtyName} demo specialty.", DepartmentId = departments[i].Id, IsActive = true };
                db.Specialties.Add(specialty);
            }
            specialties.Add(specialty);
        }
        await db.SaveChangesAsync(ct);

        var generatedPassword = default(string);
        var passwordToUse = configuredPassword ?? Environment.GetEnvironmentVariable("MEDICORE_DEMO_PASSWORD");
        if (!string.IsNullOrEmpty(passwordToUse) && (passwordToUse.Length < 16 || !passwordToUse.Any(char.IsLetter) || !passwordToUse.Any(char.IsDigit)))
            throw new InvalidOperationException("MEDICORE_DEMO_PASSWORD must contain at least 16 characters, including a letter and a number.");
        async Task<User> GetOrCreateUser(string email, string role)
        {
            var normalized = email.ToUpperInvariant();
            var existing = await db.Users.SingleOrDefaultAsync(x => x.NormalizedEmail == normalized, ct);
            if (existing is not null)
            {
                if (existing.Role != role) throw new InvalidOperationException($"Demo identity collision for {email}; refusing to alter an existing account.");
                return existing;
            }
            if (passwordToUse is null)
            {
                generatedPassword ??= Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)) + "a1";
                passwordToUse = generatedPassword;
            }
            var user = new User { Username = email, Email = email, NormalizedEmail = normalized, Role = role, EmailVerified = true, IsActive = true, CreatedAtUtc = now };
            user.HashedPassword = passwordHasher.HashPassword(user, passwordToUse);
            db.Users.Add(user);
            return user;
        }

        var doctors = new List<Doctor>();
        for (var i = 0; i < DepartmentCatalog.Length; i++)
        {
            var email = $"doctor{i + 1:00}@medicore.example.test";
            var user = await GetOrCreateUser(email, "Doctor");
            var doctor = await db.Doctors.SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
            if (doctor is null)
            {
                var (given, family) = DoctorNames[i];
                doctor = new Doctor
                {
                    User = user, Name = $"Dr. {given} {family}", Specialty = specialties[i].Name, SpecialtyId = specialties[i].Id,
                    DepartmentId = departments[i].Id, DateOfBirth = new DateTime(1972 + i, 2 + i % 9, 8 + i % 18),
                    Gender = i % 2 == 0 ? "Female" : "Male", PhoneNumber = $"+1-202-555-01{i:00}", Address = "MediCore Demo Campus",
                    MedicalLicenseNumber = $"DEMO-LIC-{i + 1:0000}", Qualifications = i % 2 == 0 ? "MD, Board Certified" : "MD, MSc, Board Certified",
                    YearsOfExperience = 5 + i * 2, ConsultationFee = 80 + i * 5, Biography = $"Synthetic demo clinician in {specialties[i].Name}.",
                    EmploymentStatus = i == 9 ? "Part-time" : "Full-time", IsActive = true
                };
                db.Doctors.Add(doctor);
            }
            doctors.Add(doctor);
        }
        await db.SaveChangesAsync(ct);

        var admin = await GetOrCreateUser(string.IsNullOrWhiteSpace(configuredAdminEmail) ? "admin@medicore.example.test" : configuredAdminEmail.Trim(), "Admin");
        var patients = new List<Patient>();
        for (var i = 0; i < PatientNames.Length; i++)
        {
            var email = $"patient{i + 1:00}@medicore.example.test";
            var user = await GetOrCreateUser(email, "Patient");
            var patient = await db.Patients.SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
            if (patient is null)
            {
                var (given, family) = PatientNames[i];
                var birth = new DateTime(1945 + (i * 7 % 60), 1 + i % 12, 2 + i % 26);
                patient = new Patient
                {
                    User = user, Name = $"{given} {family}", Age = Math.Max(1, now.Year - birth.Year), DateOfBirth = birth,
                    Gender = i % 2 == 0 ? "Female" : "Male", Address = $"{100 + i} Demo Avenue, Sample City",
                    PhoneNumber = $"+1-202-555-01{i:00}", EmergencyContact = "Demo contact: +1-202-555-0199",
                    BloodType = BloodTypes[i % BloodTypes.Length], Doctor = doctors[i % doctors.Count]
                };
                db.Patients.Add(patient);
            }
            patients.Add(patient);
        }
        await db.SaveChangesAsync(ct);

        for (var i = 0; i < doctors.Count; i++)
        {
            if (!await db.DoctorAvailabilities.AnyAsync(x => x.DoctorId == doctors[i].Id, ct))
                for (var day = 1; day <= 5; day++) db.DoctorAvailabilities.Add(new DoctorAvailability { DoctorId = doctors[i].Id, DayOfWeek = day, StartsAtUtc = new TimeOnly(8, 0), EndsAtUtc = new TimeOnly(16, 0) });
        }

        for (var i = 0; i < patients.Count; i++)
        {
            var patient = patients[i]; var doctor = doctors[i % doctors.Count];
            var historicalDate = now.Date.AddDays(-12 - i);
            var nextBusinessDay = now.Date.AddDays(7 + i / 10);
            while (nextBusinessDay.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) nextBusinessDay = nextBusinessDay.AddDays(1);
            var minuteOffset = (i / doctors.Count) * 30;
            var time = new TimeOnly(8 + minuteOffset / 60, minuteOffset % 60);
            if (!await db.MedicalRecords.AnyAsync(x => x.PatientId == patient.Id, ct))
                db.MedicalRecords.Add(new MedicalRecord { PatientId = patient.Id, DoctorId = doctor.Id, RecordType = "Visit", Description = "Synthetic routine follow-up for demonstration.", Diagnosis = i % 2 == 0 ? "Seasonal allergic rhinitis" : "Essential hypertension", ClinicalNotes = "Synthetic demo note. No real patient information.", TreatmentPlan = "Continue the documented care plan and monitor symptoms.", FollowUpRecommendation = "Review with the care team in four weeks.", RecordedAt = historicalDate });
            if (!await db.PatientClinicalFacts.AnyAsync(x => x.PatientId == patient.Id, ct))
            {
                db.PatientClinicalFacts.Add(new PatientClinicalFact { PatientId = patient.Id, DoctorId = doctor.Id, Kind = "Allergy", Name = Allergies[i % Allergies.Length], Details = "Synthetic demo entry; verify clinically before any real use.", RecordedAtUtc = historicalDate });
                db.PatientClinicalFacts.Add(new PatientClinicalFact { PatientId = patient.Id, DoctorId = doctor.Id, Kind = "ChronicDisease", Name = i % 2 == 0 ? "Mild asthma" : "Hypertension", Details = "Synthetic demo history.", RecordedAtUtc = historicalDate });
            }
            if (!await db.PatientVitalSigns.AnyAsync(x => x.PatientId == patient.Id, ct))
                db.PatientVitalSigns.Add(new PatientVitalSign { PatientId = patient.Id, DoctorId = doctor.Id, TemperatureCelsius = 36.6m + (i % 4) * 0.1m, PulseBpm = 65 + i % 25, SystolicMmHg = 110 + i % 25, DiastolicMmHg = 70 + i % 15, RespiratoryRate = 14 + i % 5, WeightKg = 55 + i % 35, HeightCm = 155 + i % 30, OxygenSaturationPercent = 96 + i % 5, RecordedAtUtc = historicalDate });
            if (i % 2 == 0 && !await db.Prescriptions.AnyAsync(x => x.PatientId == patient.Id, ct))
                db.Prescriptions.Add(new Prescription { PatientId = patient.Id, DoctorId = doctor.Id, Medication = i % 4 == 0 ? "Cetirizine" : "Lisinopril", Dosage = "10 mg", Frequency = "Once daily", Duration = "30 days", PrescribedAt = historicalDate });
            if (i % 3 == 0 && !await db.LabResults.AnyAsync(x => x.PatientId == patient.Id, ct))
                db.LabResults.Add(new LabResult { PatientId = patient.Id, DoctorId = doctor.Id, TestName = i % 2 == 0 ? "Complete blood count" : "Lipid panel", ResultSummary = "Synthetic demo result for UI demonstration.", Status = i % 6 == 0 ? "Abnormal" : "Available", ResultDate = historicalDate });

            if (!await db.Appointments.AnyAsync(x => x.PatientId == patient.Id, ct))
            {
                var status = (i % 4) switch { 0 => "Pending", 1 => "Confirmed", 2 => "Completed", _ => "Cancelled" };
                var date = status is "Completed" or "Cancelled" ? historicalDate : nextBusinessDay;
                db.Appointments.Add(new Appointment { PatientId = patient.Id, DoctorId = doctor.Id, StartsAt = date.Add(time.ToTimeSpan()), Status = status,
                    Reason = "Synthetic routine consultation", CancellationReason = status == "Cancelled" ? "Synthetic demo cancellation" : null, CreatedAt = status is "Completed" or "Cancelled" ? historicalDate.AddDays(-1) : now });
            }
        }
        await db.SaveChangesAsync(ct);

        if (!await db.AdminAuditLogs.AnyAsync(x => x.Action == "DemoDataSeeded", ct))
            db.AdminAuditLogs.Add(new AdminAuditLog { ActorUserId = admin.Id, ActorRole = "Admin", Action = "DemoDataSeeded", EntityType = "DemoDataset", EntityId = "medicore-demo-v1", OccurredAtUtc = now, SafeMetadataJson = "{\"synthetic\":true,\"patients\":40,\"doctors\":10}" });
        await db.SaveChangesAsync(ct);

        var newlyCreated = generatedPassword;
        return new DemoSeedResult(DepartmentCatalog.Length, DepartmentCatalog.Length, doctors.Count, patients.Count,
            await db.Appointments.CountAsync(ct), newlyCreated);
    }
}
