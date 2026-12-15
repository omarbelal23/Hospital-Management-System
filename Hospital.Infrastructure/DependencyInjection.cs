using Hospital.Application.Abstractions.Repositories;
using Hospital.Application.Abstractions.Services;
using Hospital.Application.Services;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Hospital.Infrastructure.Repositories;
using Hospital.Infrastructure.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Hospital.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
        services.AddDbContext<HospitalDbContext>(options => options.UseSqlServer(connectionString,
            sql => sql.MigrationsAssembly("Hospital.API")));
        services.AddScoped<IDoctorRepository, DoctorRepository>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAdminRepository, AdminRepository>();
        services.AddScoped<IPatientPortalRepository, PatientPortalRepository>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddHttpClient<ResendEmailSender>(client => client.Timeout = TimeSpan.FromSeconds(15));
        services.AddTransient<GmailSmtpEmailSender>();
        services.AddScoped<IEmailSender>(serviceProvider =>
        {
            var provider = configuration["Email:Provider"];
            return provider?.ToLowerInvariant() switch
            {
                "resend" => serviceProvider.GetRequiredService<ResendEmailSender>(),
                "gmailsmtp" => serviceProvider.GetRequiredService<GmailSmtpEmailSender>(),
                _ => new UnconfiguredEmailSender()
            };
        });
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<IPasswordHasher<EmailVerification>, PasswordHasher<EmailVerification>>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordResetTicketService>(serviceProvider =>
        {
            var key = configuration["PasswordReset:TicketKey"] ?? configuration["Jwt:Key"];
            if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
                throw new InvalidOperationException("Configure Jwt:Key (or PasswordReset:TicketKey) with at least 32 characters to sign password reset tickets.");
            return new PasswordResetTicketService(key, serviceProvider.GetRequiredService<TimeProvider>());
        });
        return services;
    }
}

internal sealed class UnconfiguredEmailSender : IEmailSender
{
    public Task SendVerificationCodeAsync(string email, string code, string purpose, CancellationToken ct = default) =>
        Task.FromException(new EmailProviderUnavailableException("Email delivery provider is not configured."));
}
