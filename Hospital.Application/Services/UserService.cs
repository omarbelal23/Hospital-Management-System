using Hospital.Application.Abstractions.Repositories;
using Hospital.Application.Abstractions.Services;
using Hospital.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Hospital.Application.Services;

public sealed class UserService(IUserRepository users, IPasswordHasher<User> passwordHasher, IJwtTokenService tokens) : IUserService
{
    public async Task<string?> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var user = await users.GetByUsernameAsync(username.Trim(), ct);
        if (user is null || passwordHasher.VerifyHashedPassword(user, user.HashedPassword, password) == PasswordVerificationResult.Failed) return null;
        return tokens.CreateToken(user);
    }

    public async Task RegisterAsync(string username, string password, CancellationToken ct = default)
    {
        var normalized = username.Trim();
        if (await users.GetByUsernameAsync(normalized, ct) is not null) throw new InvalidOperationException("Username is already registered.");
        var user = new User { Username = normalized, Role = "Patient" };
        user.HashedPassword = passwordHasher.HashPassword(user, password);
        await users.AddAsync(user, ct);
    }
}
