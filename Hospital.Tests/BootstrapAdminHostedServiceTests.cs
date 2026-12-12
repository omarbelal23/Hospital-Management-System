using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Hospital.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hospital.Tests;

public sealed class BootstrapAdminHostedServiceTests
{
    private const string OwnerEmail = "owner@example.test";
    private const string BootstrapPassword = "OneTime-Strong-Owner-Password-9472";

    [Fact]
    public async Task StartAsync_CreatesVerifiedAdminWithIdentityHashedPasswordAndAuditLog()
    {
        using var provider = CreateProvider();
        var service = CreateService(provider, Configuration(OwnerEmail, BootstrapPassword));

        await service.StartAsync(CancellationToken.None);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalDbContext>();
        var admin = await db.Users.SingleAsync();
        Assert.Equal(OwnerEmail, admin.Email);
        Assert.Equal(OwnerEmail.ToUpperInvariant(), admin.NormalizedEmail);
        Assert.Equal("Admin", admin.Role);
        Assert.True(admin.EmailVerified);
        Assert.True(admin.IsActive);
        Assert.NotEqual(BootstrapPassword, admin.HashedPassword);

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(admin, admin.HashedPassword, BootstrapPassword));
        var audit = await db.AdminAuditLogs.SingleAsync();
        Assert.Equal(admin.Id, audit.ActorUserId);
        Assert.Equal("AdminBootstrapped", audit.Action);
    }

    [Fact]
    public async Task StartAsync_NoConfiguration_DoesNotCreateAdmin()
    {
        using var provider = CreateProvider();
        var service = CreateService(provider, Configuration(null, null));

        await service.StartAsync(CancellationToken.None);

        using var scope = provider.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<HospitalDbContext>().Users.ToListAsync());
    }

    [Fact]
    public async Task StartAsync_ExistingAdmin_IsIdempotentAndDoesNotCreateAnother()
    {
        using var provider = CreateProvider();
        using (var seedScope = provider.CreateScope())
        {
            seedScope.ServiceProvider.GetRequiredService<HospitalDbContext>().Users.Add(new User
            {
                Username = "existing-admin", Email = "existing-admin@example.test", Role = "Admin",
                EmailVerified = true, IsActive = true, HashedPassword = "already-hashed"
            });
            await seedScope.ServiceProvider.GetRequiredService<HospitalDbContext>().SaveChangesAsync();
        }
        var service = CreateService(provider, Configuration(OwnerEmail, BootstrapPassword));

        await service.StartAsync(CancellationToken.None);

        using var scope = provider.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<HospitalDbContext>().Users.CountAsync());
    }

    [Fact]
    public async Task StartAsync_OwnerEmailBelongsToPatient_RefusesToPromoteOrChangeAccount()
    {
        using var provider = CreateProvider();
        using (var seedScope = provider.CreateScope())
        {
            seedScope.ServiceProvider.GetRequiredService<HospitalDbContext>().Users.Add(new User
            {
                Username = OwnerEmail, Email = OwnerEmail, NormalizedEmail = OwnerEmail.ToUpperInvariant(),
                Role = "Patient", EmailVerified = true, IsActive = true, HashedPassword = "existing-hash"
            });
            await seedScope.ServiceProvider.GetRequiredService<HospitalDbContext>().SaveChangesAsync();
        }
        var service = CreateService(provider, Configuration(OwnerEmail, BootstrapPassword));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.StartAsync(CancellationToken.None));

        using var verifyScope = provider.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<HospitalDbContext>();
        var existing = await db.Users.SingleAsync();
        Assert.Equal("Patient", existing.Role);
        Assert.Equal("existing-hash", existing.HashedPassword);
        Assert.Empty(await db.AdminAuditLogs.ToListAsync());
    }

    [Fact]
    public async Task StartAsync_WeakBootstrapPassword_FailsBeforeWriting()
    {
        using var provider = CreateProvider();
        var service = CreateService(provider, Configuration(OwnerEmail, "weak"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.StartAsync(CancellationToken.None));

        using var scope = provider.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<HospitalDbContext>().Users.ToListAsync());
    }

    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        var databaseName = Guid.NewGuid().ToString();
        services.AddDbContext<HospitalDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        return services.BuildServiceProvider();
    }

    private static BootstrapAdminHostedService CreateService(IServiceProvider provider, IConfiguration configuration) =>
        new(provider.GetRequiredService<IServiceScopeFactory>(), configuration, new TestHostEnvironment(),
            NullLogger<BootstrapAdminHostedService>.Instance);

    private static IConfiguration Configuration(string? email, string? password) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["BootstrapAdmin:Email"] = email,
            ["BootstrapAdmin:Password"] = password
        })
        .Build();

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Production";
        public string ApplicationName { get; set; } = "Hospital.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
