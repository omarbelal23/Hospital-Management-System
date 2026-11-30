using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Hospital.Infrastructure.Security;

public sealed class BootstrapAdminHostedService(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<BootstrapAdminHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var email = configuration["BootstrapAdmin:Email"]?.Trim();
        var password = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("BootstrapAdmin credentials are not configured; no automatic Admin bootstrap was attempted.");
            return;
        }
        if (password.Length < 16 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw new InvalidOperationException("BootstrapAdmin:Password must contain at least 16 characters, including a letter and a number.");

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        if (await db.Users.AnyAsync(u => u.Role == "Admin", cancellationToken)) return;
        var normalized = email.ToUpperInvariant();
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == normalized || u.Username.ToUpper() == normalized, cancellationToken))
            throw new InvalidOperationException("BootstrapAdmin:Email is already assigned to a non-Admin account; refusing to promote it automatically.");

        var user = new User
        {
            Username = email, Email = email, NormalizedEmail = normalized, Role = "Admin", EmailVerified = true, IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        user.HashedPassword = hasher.HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        db.AdminAuditLogs.Add(new AdminAuditLog
        {
            ActorUserId = user.Id, ActorRole = "Admin", Action = "AdminBootstrapped", EntityType = "User",
            EntityId = user.Id.ToString(), OccurredAtUtc = DateTime.UtcNow, SafeMetadataJson = "{\"source\":\"configuration-bootstrap\"}"
        });
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Bootstrapped the initial MediCore Admin account {Email} in {Environment}.", email, environment.EnvironmentName);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
