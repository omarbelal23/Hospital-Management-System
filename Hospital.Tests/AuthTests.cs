using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Hospital.API.Controllers;
using Hospital.Application.Abstractions.Repositories;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Dtos;
using Hospital.Application.Services;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Hospital.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hospital.Tests;

public sealed class AuthTests
{
    [Fact]
    public void LoginApiContract_BindsEmailAndPasswordWithoutLegacyUsername()
    {
        const string requestJson = "{\"email\":\"patient@example.com\",\"password\":\"SecurePass123\"}";
        var request = JsonSerializer.Deserialize<LoginDTO>(requestJson, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.NotNull(request);
        Assert.Equal("patient@example.com", request.Email);
        Assert.Equal("SecurePass123", request.Password);
        Assert.Null(typeof(LoginDTO).GetProperty("Username"));
        var login = typeof(UserController).GetMethod(nameof(UserController.Login));
        Assert.NotNull(login);
        Assert.Equal(typeof(LoginDTO), login.GetParameters().Single().ParameterType);
    }

    [Fact]
    public void RegistrationDto_RejectsMissingConsentAndWeakPassword()
    {
        var dto = ValidRegistration();
        dto.AcceptPrivacyPolicy = false;
        dto.Password = "short";
        var results = Validate(dto);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(dto.AcceptPrivacyPolicy)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(dto.Password)));
    }

    [Fact]
    public async Task Registration_NormalizesEmailAndPersistsOnlyPasswordHash()
    {
        var env = new TestEnvironment();
        await env.Service.RegisterAsync(ValidRegistration());
        var user = Assert.Single(env.Repository.Users);
        Assert.Equal("PATIENT@EXAMPLE.COM", user.NormalizedEmail);
        Assert.False(user.EmailVerified);
        Assert.NotEqual("SecurePass123", user.HashedPassword);
        Assert.Matches("^[0-9]{6}$", env.Email.LastCode!);
        Assert.Single(env.Repository.Patients);
    }

    [Fact]
    public async Task DuplicateEmail_IsRejectedRegardlessOfCase()
    {
        var env = new TestEnvironment();
        await env.Service.RegisterAsync(ValidRegistration());
        var duplicate = ValidRegistration(); duplicate.Email = "patient@example.com";
        await Assert.ThrowsAsync<InvalidOperationException>(() => env.Service.RegisterAsync(duplicate));
        Assert.Single(env.Repository.Users);
    }

    [Fact]
    public async Task Registration_CannotReuseLegacyStaffUsernameAsPatientEmail()
    {
        var env = new TestEnvironment();
        env.Repository.Users.Add(new User { Id = 1, Username = "Patient@example.com", Role = "Doctor" });
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => env.Service.RegisterAsync(ValidRegistration()));
        Assert.Contains("already exists", ex.Message);
    }

    [Fact]
    public async Task Login_IsDeniedUntilVerificationThenReturnsToken()
    {
        var env = new TestEnvironment();
        await env.Service.RegisterAsync(ValidRegistration());
        Assert.Null(await env.Service.LoginAsync("patient@example.com", "SecurePass123"));
        var verified = await env.Service.VerifyEmailAsync("patient@example.com", env.Email.LastCode!);
        Assert.True(verified.Succeeded);
        Assert.Equal("test-token", await env.Service.LoginAsync("PATIENT@example.com", "SecurePass123"));
    }

    [Fact]
    public async Task Verification_RejectsExpiredCode()
    {
        var env = new TestEnvironment();
        await env.Service.RegisterAsync(ValidRegistration());
        env.Clock.Advance(TimeSpan.FromMinutes(11));
        Assert.False((await env.Service.VerifyEmailAsync("patient@example.com", env.Email.LastCode!)).Succeeded);
        Assert.False(env.Repository.Users[0].EmailVerified);
    }

    [Fact]
    public async Task Verification_LimitsAttemptsAndResendCooldown()
    {
        var env = new TestEnvironment();
        await env.Service.RegisterAsync(ValidRegistration());
        for (var i = 0; i < 5; i++) Assert.False((await env.Service.VerifyEmailAsync("patient@example.com", "000000")).Succeeded);
        Assert.False((await env.Service.VerifyEmailAsync("patient@example.com", env.Email.LastCode!)).Succeeded);
        var cooldown = await env.Service.ResendVerificationAsync("patient@example.com");
        Assert.False(cooldown.Succeeded);
        env.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True((await env.Service.ResendVerificationAsync("patient@example.com")).Succeeded);
        Assert.NotEqual("000000", env.Email.LastCode);
    }

    [Fact]
    public async Task PasswordReset_RequiresVerifiedEmailAndCodeThenChangesHash()
    {
        var env = new TestEnvironment();
        await env.Service.RegisterAsync(ValidRegistration());
        await env.Service.VerifyEmailAsync("patient@example.com", env.Email.LastCode!);
        var oldHash = env.Repository.Users[0].HashedPassword;
        Assert.True((await env.Service.RequestPasswordResetAsync("patient@example.com")).Succeeded);
        var verified = await env.Service.VerifyPasswordResetCodeAsync("patient@example.com", env.Email.LastCode!);
        Assert.True(verified.Succeeded);
        Assert.False(string.IsNullOrWhiteSpace(verified.Ticket));
        Assert.True((await env.Service.ResetPasswordAsync(verified.Ticket!, "NewSecure456789", default)).Succeeded);
        // The ticket is single use.
        Assert.False((await env.Service.ResetPasswordAsync(verified.Ticket!, "AnotherSecure456789", default)).Succeeded);
        Assert.NotEqual(oldHash, env.Repository.Users[0].HashedPassword);
        Assert.Null(await env.Service.LoginAsync("patient@example.com", "SecurePass123"));
        Assert.Equal("test-token", await env.Service.LoginAsync("patient@example.com", "NewSecure456789"));
    }

    [Fact]
    public void PatientPortal_RequiresPatientRole()
    {
        var authorize = typeof(PatientPortalController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.Equal("Patient", authorize?.Roles);
    }

    [Fact]
    public void AdminApi_RequiresAdminRoleAtControllerLevel()
    {
        var authorize = typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal("Admin", authorize.Roles);
        Assert.DoesNotContain(typeof(AdminController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly),
            method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("Patient", false)]
    [InlineData("Doctor", false)]
    [InlineData("Admin", true)]
    public async Task AdminRolePolicy_RejectsNonAdminsAndAllowsAdmins(string? role, bool expected)
    {
        var services = new ServiceCollection().AddLogging().AddAuthorization().BuildServiceProvider();
        var authorizer = services.GetRequiredService<IAuthorizationService>();
        var identity = new ClaimsIdentity(role is null ? [] : [new Claim(ClaimTypes.Role, role)], role is null ? null : "test");
        var principal = new ClaimsPrincipal(identity);
        var result = await authorizer.AuthorizeAsync(principal, resource: null, new RolesAuthorizationRequirement(["Admin"]));
        Assert.Equal(expected, result.Succeeded);
    }

    [Fact]
    public void LegacyPatientDirectory_RequiresAdminRoleForEveryAction()
    {
        foreach (var method in typeof(PatientsController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            Assert.Equal("Admin", method.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
    }

    [Fact]
    public void PublicAuthEndpoints_AreRateLimited()
    {
        foreach (var endpoint in new[] { "Login", "Register", "VerifyEmail", "ResendVerification", "ForgotPassword", "ResetPassword" })
        {
            var method = typeof(UserController).GetMethods().Single(m => m.Name == endpoint);
            Assert.Equal("public-auth", method.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName);
        }
    }

    [Fact]
    public async Task PatientRepository_OnlyReturnsProfileBoundToRequestedUser()
    {
        var options = new DbContextOptionsBuilder<HospitalDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HospitalDbContext(options);
        db.Patients.AddRange(new Patient { UserId = 10, Name = "A" }, new Patient { UserId = 20, Name = "B" });
        await db.SaveChangesAsync();
        var repository = new PatientPortalRepository(db);
        Assert.Equal("A", (await repository.GetPatientForUserAsync(10))?.Name);
        Assert.Null(await repository.GetPatientForUserAsync(999));
        db.Appointments.Add(new Appointment { Id = 5, PatientId = 1, DoctorId = 1, StartsAt = DateTime.UtcNow, Status = "Confirmed" });
        await db.SaveChangesAsync();
        Assert.Null(await repository.GetPatientAppointmentAsync(2, 5));
    }

    [Fact]
    public async Task DoctorRepository_OnlyReturnsAppointmentsAssignedToThatDoctor()
    {
        var options = new DbContextOptionsBuilder<HospitalDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HospitalDbContext(options);
        db.Patients.AddRange(new Patient { Id = 1, Name = "Patient A" }, new Patient { Id = 2, Name = "Patient B" });
        db.Doctors.AddRange(new Doctor { Id = 10, Name = "Doctor A" }, new Doctor { Id = 20, Name = "Doctor B" });
        db.Appointments.AddRange(
            new Appointment { Id = 101, PatientId = 1, DoctorId = 10, StartsAt = DateTime.UtcNow, Status = "Pending" },
            new Appointment { Id = 202, PatientId = 2, DoctorId = 20, StartsAt = DateTime.UtcNow, Status = "Pending" });
        await db.SaveChangesAsync();
        var repository = new PatientPortalRepository(db);
        var appointments = await repository.GetDoctorAppointmentsAsync(10);
        var appointment = Assert.Single(appointments);
        Assert.Equal(101, appointment.Id);
        Assert.Equal(1, appointment.PatientId);
    }

    private static List<ValidationResult> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results;
    }

    private static RegisterDTO ValidRegistration() => new()
    {
        FullName = "Test Patient", Email = "Patient@Example.com", PhoneNumber = "+12025550123",
        DateOfBirth = new DateTime(1990, 1, 1), Gender = "Other", Address = "123 Example Street",
        EmergencyContact = "Contact +12025550111", Password = "SecurePass123", ConfirmPassword = "SecurePass123", AcceptPrivacyPolicy = true
    };

    private sealed class TestEnvironment
    {
        public readonly FakeRepository Repository = new();
        public readonly FakeEmail Email = new();
        public readonly MutableTimeProvider Clock = new();
        public UserService Service { get; }
        public TestEnvironment()
        {
            Service = new UserService(Repository, new PasswordHasher<User>(), new PasswordHasher<EmailVerification>(), new FakeTokens(), Email, new PasswordResetTicketService("test-signing-key-for-password-reset-tickets", Clock), Clock);
        }
    }

    private sealed class FakeRepository : IUserRepository
    {
        public List<User> Users { get; } = [];
        public List<Patient> Patients { get; } = [];
        public List<EmailVerification> Challenges { get; } = [];
        public Task<User?> GetByUsernameAsync(string username, CancellationToken ct = default) => Task.FromResult(Users.SingleOrDefault(u => string.Equals(u.Username, username.Trim(), StringComparison.OrdinalIgnoreCase)));
        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) => Task.FromResult(Users.SingleOrDefault(u => u.NormalizedEmail == normalizedEmail));
        public Task CreatePatientRegistrationAsync(User user, Patient patient, EmailVerification verification, CancellationToken ct = default)
        {
            user.Id = Users.Count + 1; patient.User = user; patient.UserId = user.Id; verification.User = user; verification.UserId = user.Id;
            Users.Add(user); Patients.Add(patient); Challenges.Add(verification); return Task.CompletedTask;
        }
        public Task<EmailVerification?> GetLatestVerificationAsync(int userId, string purpose, CancellationToken ct = default) => Task.FromResult(Challenges.Where(c => c.UserId == userId && c.Purpose == purpose).OrderByDescending(c => c.SentAtUtc).FirstOrDefault());
        public Task AddVerificationAsync(EmailVerification verification, CancellationToken ct = default) { verification.Id = Challenges.Count + 1; Challenges.Add(verification); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeEmail : IEmailSender
    {
        public string? LastCode { get; private set; }
        public Task SendVerificationCodeAsync(string email, string code, string purpose, CancellationToken ct = default) { LastCode = code; return Task.CompletedTask; }
    }

    private sealed class FakeTokens : IJwtTokenService { public string CreateToken(User user) => "test-token"; }

    private sealed class MutableTimeProvider : TimeProvider
    {
        private DateTimeOffset now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan amount) => now += amount;
    }
}
