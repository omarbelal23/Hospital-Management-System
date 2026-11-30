using Hospital.Domain.Entities;

namespace Hospital.Application.Abstractions.Repositories;

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default);
    Task CreatePatientRegistrationAsync(User user, Patient patient, EmailVerification verification, CancellationToken ct = default);
    Task<EmailVerification?> GetLatestVerificationAsync(int userId, string purpose, CancellationToken ct = default);
    Task AddVerificationAsync(EmailVerification verification, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
