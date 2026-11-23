using Hospital.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Data;

public sealed class HospitalDbContext(DbContextOptions<HospitalDbContext> options) : DbContext(options)
{
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<LabResult> LabResults => Set<LabResult>();
    public DbSet<PatientNotification> PatientNotifications => Set<PatientNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Patient>().HasOne(p => p.User).WithOne(u => u.Patient)
            .HasForeignKey<Patient>(p => p.UserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Doctor>().HasOne(d => d.User).WithOne(u => u.Doctor)
            .HasForeignKey<Doctor>(d => d.UserId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Patient>().HasOne(p => p.Doctor).WithMany(d => d.Patients)
            .HasForeignKey(p => p.DoctorId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Patient>().HasIndex(p => p.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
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

        modelBuilder.Entity<Appointment>().Property(a => a.Reason).HasMaxLength(1000);
        modelBuilder.Entity<Appointment>().Property(a => a.Status).HasMaxLength(20).IsRequired();
        modelBuilder.Entity<MedicalRecord>().Property(r => r.RecordType).HasMaxLength(200).IsRequired();
        modelBuilder.Entity<MedicalRecord>().Property(r => r.Description).HasMaxLength(2000).IsRequired();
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
