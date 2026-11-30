using Hospital.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Data;

public sealed class HospitalDbContext(DbContextOptions<HospitalDbContext> options) : DbContext(options)
{
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<User> Users => Set<User>();
    public DbSet<EmailVerification> EmailVerifications => Set<EmailVerification>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<DoctorAvailability> DoctorAvailabilities => Set<DoctorAvailability>();
    public DbSet<DoctorTimeOff> DoctorTimeOffs => Set<DoctorTimeOff>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<LabResult> LabResults => Set<LabResult>();
    public DbSet<PatientNotification> PatientNotifications => Set<PatientNotification>();
    public DbSet<PatientClinicalFact> PatientClinicalFacts => Set<PatientClinicalFact>();
    public DbSet<PatientVitalSign> PatientVitalSigns => Set<PatientVitalSign>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Patient>().HasOne(p => p.User).WithOne(u => u.Patient)
            .HasForeignKey<Patient>(p => p.UserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Doctor>().HasOne(d => d.User).WithOne(u => u.Doctor)
            .HasForeignKey<Doctor>(d => d.UserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Patient>().HasOne(p => p.Doctor).WithMany(d => d.Patients)
            .HasForeignKey(p => p.DoctorId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Doctor>().HasOne(d => d.Department).WithMany(d => d.Doctors).HasForeignKey(d => d.DepartmentId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Doctor>().HasOne(d => d.SpecialtyInfo).WithMany(s => s.Doctors).HasForeignKey(d => d.SpecialtyId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Specialty>().HasOne(s => s.Department).WithMany(d => d.Specialties).HasForeignKey(s => s.DepartmentId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Department>().HasIndex(d => d.NormalizedName).IsUnique();
        modelBuilder.Entity<Specialty>().HasIndex(s => s.NormalizedName).IsUnique();
        modelBuilder.Entity<Doctor>().HasIndex(d => d.MedicalLicenseNumber).IsUnique().HasFilter("[MedicalLicenseNumber] IS NOT NULL");
        modelBuilder.Entity<Doctor>().Property(d => d.IsActive).HasDefaultValue(true);
        modelBuilder.Entity<Doctor>().Property(d => d.Gender).HasMaxLength(30);
        modelBuilder.Entity<Doctor>().Property(d => d.PhoneNumber).HasMaxLength(30);
        modelBuilder.Entity<Doctor>().Property(d => d.Address).HasMaxLength(300);
        modelBuilder.Entity<Doctor>().Property(d => d.MedicalLicenseNumber).HasMaxLength(80);
        modelBuilder.Entity<Doctor>().Property(d => d.Qualifications).HasMaxLength(500);
        modelBuilder.Entity<Doctor>().Property(d => d.ConsultationFee).HasPrecision(10, 2);
        modelBuilder.Entity<Doctor>().Property(d => d.Biography).HasMaxLength(3000);
        modelBuilder.Entity<Doctor>().Property(d => d.EmploymentStatus).HasMaxLength(30).IsRequired();
        modelBuilder.Entity<Department>().Property(d => d.Name).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Department>().Property(d => d.NormalizedName).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Department>().Property(d => d.Description).HasMaxLength(1000);
        modelBuilder.Entity<Department>().Property(d => d.Location).HasMaxLength(150);
        modelBuilder.Entity<Department>().Property(d => d.ContactNumber).HasMaxLength(30);
        modelBuilder.Entity<Specialty>().Property(s => s.Name).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Specialty>().Property(s => s.NormalizedName).HasMaxLength(120).IsRequired();
        modelBuilder.Entity<Specialty>().Property(s => s.Description).HasMaxLength(1000);
        modelBuilder.Entity<AdminAuditLog>().Property(a => a.ActorRole).HasMaxLength(40).IsRequired();
        modelBuilder.Entity<AdminAuditLog>().Property(a => a.Action).HasMaxLength(100).IsRequired();
        modelBuilder.Entity<AdminAuditLog>().Property(a => a.EntityType).HasMaxLength(80).IsRequired();
        modelBuilder.Entity<AdminAuditLog>().Property(a => a.EntityId).HasMaxLength(80).IsRequired();
        modelBuilder.Entity<AdminAuditLog>().Property(a => a.SafeMetadataJson).HasMaxLength(2000);
        modelBuilder.Entity<AdminAuditLog>().Property(a => a.IpAddress).HasMaxLength(64);
        modelBuilder.Entity<AdminAuditLog>().HasIndex(a => a.OccurredAtUtc);
        modelBuilder.Entity<Doctor>().Property(d => d.EmploymentStatus).HasDefaultValue("Full-time");
        modelBuilder.Entity<User>().Property(u => u.IsActive).HasDefaultValue(true);
        modelBuilder.Entity<User>().Property(u => u.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
        modelBuilder.Entity<User>().HasIndex(u => new { u.Role, u.CreatedAtUtc });
        modelBuilder.Entity<Patient>().HasIndex(p => p.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
        modelBuilder.Entity<User>().HasIndex(u => u.NormalizedEmail).IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        modelBuilder.Entity<User>().Property(u => u.Email).HasMaxLength(254);
        modelBuilder.Entity<User>().Property(u => u.NormalizedEmail).HasMaxLength(254);
        modelBuilder.Entity<EmailVerification>().Property(v => v.Purpose).HasMaxLength(40).IsRequired();
        modelBuilder.Entity<EmailVerification>().Property(v => v.CodeHash).HasMaxLength(500).IsRequired();
        modelBuilder.Entity<EmailVerification>().Property(v => v.Version).IsRowVersion();
        modelBuilder.Entity<EmailVerification>().HasOne(v => v.User).WithMany(u => u.EmailVerifications)
            .HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<EmailVerification>().HasIndex(v => new { v.UserId, v.Purpose, v.SentAtUtc });
        modelBuilder.Entity<Patient>().Property(p => p.EmergencyContact).HasMaxLength(150);
        modelBuilder.Entity<Patient>().Property(p => p.BloodType).HasMaxLength(5);
        modelBuilder.Entity<Doctor>().HasIndex(d => d.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
        modelBuilder.Entity<Appointment>().HasIndex(a => new { a.DoctorId, a.StartsAt }).IsUnique()
            .HasFilter("[Status] <> 'Cancelled' AND [Status] <> 'Rejected' AND [Status] <> 'Completed'");
        modelBuilder.Entity<Appointment>().HasIndex(a => new { a.PatientId, a.StartsAt })
            .HasFilter("[Status] <> 'Cancelled' AND [Status] <> 'Rejected' AND [Status] <> 'Completed'");
        modelBuilder.Entity<Appointment>().HasOne(a => a.Patient).WithMany().HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Appointment>().HasOne(a => a.Doctor).WithMany().HasForeignKey(a => a.DoctorId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<MedicalRecord>().HasOne(r => r.Patient).WithMany().HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<MedicalRecord>().HasOne(r => r.Doctor).WithMany().HasForeignKey(r => r.DoctorId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Prescription>().HasOne(r => r.Patient).WithMany().HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Prescription>().HasOne(r => r.Doctor).WithMany().HasForeignKey(r => r.DoctorId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<LabResult>().HasOne(r => r.Patient).WithMany().HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<LabResult>().HasOne(r => r.Doctor).WithMany().HasForeignKey(r => r.DoctorId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<PatientNotification>().HasOne(n => n.Patient).WithMany().HasForeignKey(n => n.PatientId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<PatientClinicalFact>().HasOne(x => x.Patient).WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<PatientClinicalFact>().HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<PatientClinicalFact>().HasIndex(x => new { x.PatientId, x.RecordedAtUtc });
        modelBuilder.Entity<PatientClinicalFact>().Property(x => x.Kind).HasMaxLength(40).IsRequired();
        modelBuilder.Entity<PatientClinicalFact>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        modelBuilder.Entity<PatientClinicalFact>().Property(x => x.Details).HasMaxLength(1000);
        modelBuilder.Entity<PatientVitalSign>().HasOne(x => x.Patient).WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<PatientVitalSign>().HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<PatientVitalSign>().HasIndex(x => new { x.PatientId, x.RecordedAtUtc });
        modelBuilder.Entity<PatientVitalSign>().Property(x => x.TemperatureCelsius).HasPrecision(4, 1);
        modelBuilder.Entity<PatientVitalSign>().Property(x => x.WeightKg).HasPrecision(6, 2);
        modelBuilder.Entity<PatientVitalSign>().Property(x => x.HeightCm).HasPrecision(5, 1);

        modelBuilder.Entity<Appointment>().Property(a => a.Reason).HasMaxLength(1000);
        modelBuilder.Entity<Appointment>().Property(a => a.Status).HasMaxLength(20).IsRequired();
        modelBuilder.Entity<Appointment>().Property(a => a.CancellationReason).HasMaxLength(500);
        modelBuilder.Entity<Appointment>().HasIndex(a => a.StartsAt);
        modelBuilder.Entity<Appointment>().HasIndex(a => a.Status);
        modelBuilder.Entity<DoctorAvailability>().HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<DoctorAvailability>().HasIndex(x => new { x.DoctorId, x.DayOfWeek }).IsUnique();
        modelBuilder.Entity<DoctorTimeOff>().HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<DoctorTimeOff>().HasIndex(x => new { x.DoctorId, x.StartsAtUtc, x.EndsAtUtc });
        modelBuilder.Entity<DoctorTimeOff>().Property(x => x.Reason).HasMaxLength(300);
        modelBuilder.Entity<MedicalRecord>().Property(r => r.RecordType).HasMaxLength(200).IsRequired();
        modelBuilder.Entity<MedicalRecord>().Property(r => r.Description).HasMaxLength(2000).IsRequired();
        modelBuilder.Entity<MedicalRecord>().Property(r => r.Diagnosis).HasMaxLength(500);
        modelBuilder.Entity<MedicalRecord>().Property(r => r.ClinicalNotes).HasMaxLength(3000);
        modelBuilder.Entity<MedicalRecord>().Property(r => r.TreatmentPlan).HasMaxLength(2000);
        modelBuilder.Entity<MedicalRecord>().Property(r => r.FollowUpRecommendation).HasMaxLength(1000);
        modelBuilder.Entity<Prescription>().Property(r => r.Medication).HasMaxLength(200).IsRequired();
        modelBuilder.Entity<Prescription>().Property(r => r.Dosage).HasMaxLength(100).IsRequired();
        modelBuilder.Entity<Prescription>().Property(r => r.Frequency).HasMaxLength(200).IsRequired();
        modelBuilder.Entity<Prescription>().Property(r => r.Duration).HasMaxLength(100).IsRequired();
        modelBuilder.Entity<LabResult>().Property(r => r.TestName).HasMaxLength(200).IsRequired();
        modelBuilder.Entity<LabResult>().Property(r => r.ResultSummary).HasMaxLength(2000);
        modelBuilder.Entity<LabResult>().Property(r => r.Status).HasMaxLength(50).IsRequired();
        modelBuilder.Entity<LabResult>().Property(r => r.FileName).HasMaxLength(500);
        modelBuilder.Entity<LabResult>().Property(r => r.FileContentType).HasMaxLength(1000);
        modelBuilder.Entity<PatientNotification>().Property(n => n.Title).HasMaxLength(160).IsRequired();
        modelBuilder.Entity<PatientNotification>().Property(n => n.Message).HasMaxLength(1000).IsRequired();
        modelBuilder.Entity<PatientNotification>().Property(n => n.Kind).HasMaxLength(40).IsRequired();
        base.OnModelCreating(modelBuilder);
    }
}
