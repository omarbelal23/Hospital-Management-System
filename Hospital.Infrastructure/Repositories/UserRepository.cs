using Hospital.Application.Abstractions.Repositories;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class UserRepository(HospitalDbContext db) : IUserRepository
{
    public Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default) =>
        db.Users.SingleOrDefaultAsync(u => u.Username.ToUpper() == username.Trim().ToUpper(), ct);
    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        db.Users.Include(u => u.Patient).SingleOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);

    public async Task CreatePatientRegistrationAsync(User user, Patient patient, EmailVerification verification, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Users.Add(user);
        patient.User = user;
        db.Patients.Add(patient);
        verification.User = user;
        db.EmailVerifications.Add(verification);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public Task<EmailVerification?> GetLatestVerificationAsync(int userId, string purpose, CancellationToken ct = default) =>
        db.EmailVerifications.Where(v => v.UserId == userId && v.Purpose == purpose)
            .OrderByDescending(v => v.SentAtUtc).FirstOrDefaultAsync(ct);

    public async Task AddVerificationAsync(EmailVerification verification, CancellationToken ct = default)
    {
        db.EmailVerifications.Add(verification);
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default) => await db.SaveChangesAsync(ct);
}
