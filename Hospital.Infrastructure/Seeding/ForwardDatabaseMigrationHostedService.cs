using System.Text.RegularExpressions;
using Hospital.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Hospital.Infrastructure.Seeding;

/// <summary>
/// Applies pending EF migrations once, only when an explicit deployment marker is present
/// and the connection resolves to the authorized MediCore database. It never drops or seeds data.
/// </summary>
public sealed class ForwardDatabaseMigrationHostedService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<ForwardDatabaseMigrationHostedService> logger) : IHostedService
{
    public const string MarkerName = ".medicore-apply-forward-migrations";
    private static readonly string[] ExpectedAppliedMigrations =
    [
        "20260813091357_InitialCreate",
        "20260817110936_AddDoctorRelationShips",
        "20260817111304_MakeDoctorOptional",
        "20261101125228_Login",
        "20261121155408_AddPatientPortal",
        "20261121162314_ReleaseRejectedAppointmentSlots"
    ];
    private static readonly string[] ExpectedPendingMigrations =
    [
        "20261130125236_AddPatientEmailVerification",
        "20261130151206_AddAdminManagement",
        "20261130155759_AddPatientClinicalProfile",
        "20261130160247_AddDoctorAvailability"
    ];

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var markerPath = Path.Combine(environment.ContentRootPath, MarkerName);
        if (!File.Exists(markerPath)) return;

        var configuredConnection = configuration.GetConnectionString("DefaultConnection");
        var expectedDatabase = configuration["Release:ExpectedDatabaseName"];
        var expectedServer = configuration["Release:ExpectedServerName"];
        if (!DisposableDatabaseTarget.IsExactTarget(configuredConnection, expectedDatabase, expectedServer))
            throw new InvalidOperationException("Forward migration marker found, but the configured database is not the authorized MediCore target.");

        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalDbContext>();
        var connectionOpened = false;
        try
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
            connectionOpened = true;
            var connection = db.Database.GetDbConnection();
            if (!DisposableDatabaseTarget.IsExactTarget(connection.DataSource, connection.Database, expectedDatabase, expectedServer))
                throw new InvalidOperationException("Forward migration marker found, but the opened SQL connection is not the authorized MediCore target.");

            await using (var identity = connection.CreateCommand())
            {
                identity.CommandText = "SELECT DB_NAME();";
                var databaseName = Convert.ToString(await identity.ExecuteScalarAsync(cancellationToken));
                if (!string.Equals(databaseName, expectedDatabase, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Forward migration marker found, but SQL Server reported an unexpected database catalog.");
            }

            var applied = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToArray();
            var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToArray();
            if (!IsReviewedMigrationState(applied, pending))
                throw new InvalidOperationException("The verified MediCore database migration history is outside the reviewed six-applied/four-pending forward migration path; no migrations were run.");

            if (pending.Length == 0)
            {
                File.Delete(markerPath);
                logger.LogInformation("The reviewed forward migrations were already applied; the stale one-time marker was removed.");
                return;
            }

            logger.LogInformation("Applying {MigrationCount} forward database migrations to the verified MediCore catalog.", pending.Length);
            foreach (var migration in pending)
                logger.LogInformation("Applying EF migration {MigrationId}.", migration);

            await db.Database.MigrateAsync(cancellationToken);
            if ((await db.Database.GetPendingMigrationsAsync(cancellationToken)).Any())
                throw new InvalidOperationException("Forward migration completed without applying the complete pending migration set.");

            File.Delete(markerPath);
            logger.LogInformation("Forward database migrations completed and the one-time marker was removed.");
        }
        catch (Exception exception)
        {
            var safeException = RedactConnectionString(exception.ToString(), configuredConnection!);
            logger.LogError("Forward database migration failed. Full sanitized exception: {Exception}", safeException);
            throw;
        }
        finally
        {
            if (connectionOpened)
                await db.Database.CloseConnectionAsync();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public static bool IsReviewedMigrationState(IReadOnlyList<string> applied, IReadOnlyList<string> pending)
    {
        var expectedAll = ExpectedAppliedMigrations.Concat(ExpectedPendingMigrations).ToArray();
        if (applied.Count < ExpectedAppliedMigrations.Length || applied.Count > expectedAll.Length)
            return false;

        return applied.SequenceEqual(expectedAll.Take(applied.Count), StringComparer.Ordinal) &&
               pending.SequenceEqual(expectedAll.Skip(applied.Count), StringComparer.Ordinal);
    }

    private static string RedactConnectionString(string exception, string connectionString)
    {
        var sanitized = exception.Replace(connectionString, "[connection string redacted]", StringComparison.OrdinalIgnoreCase);
        return Regex.Replace(sanitized, "(?i)(password|pwd|user\\s*id|uid)\\s*=\\s*([^;\\r\\n]+)", "$1=[redacted]");
    }
}
