using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Hospital.DemoSeeder;

namespace Hospital.Infrastructure.Seeding;

/// <summary>Runs only when a one-time release marker is present in the deployed application root.</summary>
public sealed class DisposableDatabaseReleaseService(
    IServiceScopeFactory scopes,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<DisposableDatabaseReleaseService> logger) : IHostedService
{
    private const string ExpectedDatabase = "db83533";
    private const string StateTable = "__MediCoreReleaseState";
    private const string MarkerName = ".medicore-disposable-rebuild";

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var marker = Path.Combine(environment.ContentRootPath, MarkerName);
        if (!File.Exists(marker)) return;

        // Require a configured secret before touching the database. A generated account password
        // cannot be safely delivered to the operator by a production log or public endpoint.
        var seedPassword = configuration["MEDICORE_DEMO_PASSWORD"] ?? configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(seedPassword) || seedPassword.Length < 16 ||
            !seedPassword.Any(char.IsLetter) || !seedPassword.Any(char.IsDigit))
            throw new InvalidOperationException("Disposable database rebuild requires MEDICORE_DEMO_PASSWORD or BootstrapAdmin:Password (16+ characters with letters and digits); no database changes were made.");

        var rawConnection = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(rawConnection))
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured; disposable database rebuild did not run.");
        if (!DisposableDatabaseTarget.IsExactTarget(rawConnection))
            throw new InvalidOperationException("Configured SQL target did not exactly match the authorized MediCore database and server; no SQL connection or schema changes were attempted.");

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        try
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
            var sqlConnection = db.Database.GetDbConnection();
            if (!DisposableDatabaseTarget.IsExactTarget(sqlConnection.DataSource, sqlConnection.Database))
                throw new InvalidOperationException("The active SQL connection did not use the authorized MonsterASP Local Access endpoint and database; no schema changes were made.");
            var actualDatabase = Convert.ToString(await ScalarAsync(db, "SELECT DB_NAME();", cancellationToken));
            if (!string.Equals(actualDatabase, ExpectedDatabase, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The connected database identity did not match the authorized MediCore database; no schema changes were made.");

            await db.Database.ExecuteSqlRawAsync($"IF OBJECT_ID(N'dbo.[{StateTable}]', N'U') IS NULL CREATE TABLE dbo.[{StateTable}] (Id int NOT NULL CONSTRAINT PK_MediCoreReleaseState PRIMARY KEY CHECK (Id = 1), Status nvarchar(20) NOT NULL, CompletedUtc datetime2 NULL, MigrationCount int NULL, DepartmentCount int NULL, SpecialtyCount int NULL, DoctorCount int NULL, PatientCount int NULL, AppointmentCount int NULL);", cancellationToken);
            var previousStatus = Convert.ToString(await ScalarAsync(db, $"SELECT Status FROM dbo.[{StateTable}] WHERE Id = 1;", cancellationToken));
            if (string.Equals(previousStatus, "Complete", StringComparison.Ordinal))
            {
                File.Delete(marker);
                logger.LogInformation("MediCore database release already completed; the one-time marker was removed.");
                return;
            }
            await db.Database.ExecuteSqlRawAsync($"IF EXISTS (SELECT 1 FROM dbo.[{StateTable}] WHERE Id = 1) UPDATE dbo.[{StateTable}] SET Status = N'Running', CompletedUtc = NULL WHERE Id = 1; ELSE INSERT dbo.[{StateTable}] (Id, Status) VALUES (1, N'Running');", cancellationToken);

            var appTables = db.Model.GetEntityTypes().Select(entity => (Schema: entity.GetSchema() ?? "dbo", Name: entity.GetTableName()))
                .Where(table => table.Name is not null).Distinct().ToArray();
            if (appTables.Any(table => !string.Equals(table.Schema, "dbo", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("The application model uses a non-dbo schema; refusing the guarded disposable rebuild.");
            var expectedNames = appTables.Select(table => table.Name!).Append("__EFMigrationsHistory").ToHashSet(StringComparer.OrdinalIgnoreCase);

            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            await db.Database.ExecuteSqlRawAsync("DECLARE @result int; EXEC @result = sys.sp_getapplock @Resource = N'MediCoreDisposableDatabaseRebuild', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000; IF @result < 0 THROW 51000, 'Could not acquire MediCore database release lock.', 1;", cancellationToken);
            await EnsureOnlyExpectedTablesAsync(db, expectedNames, cancellationToken);
            await DropApplicationSchemaAsync(db, cancellationToken);
            await db.Database.MigrateAsync(cancellationToken);
            await VerifySchemaAsync(db, appTables.Select(table => table.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase), cancellationToken);

            var seed = await DemoDataSeeder.SeedAsync(db, hasher, cancellationToken, seedPassword, configuration["BootstrapAdmin:Email"]);
            if (seed.Departments != 10 || seed.Specialties != 10 || seed.Doctors != 10 || seed.Patients != 40 || seed.Appointments != 40 || seed.GeneratedPassword is not null)
                throw new InvalidOperationException("The synthetic demo seed did not match its expected counts; the database transaction was rolled back.");
            if (await db.Users.CountAsync(cancellationToken) != 51 ||
                await db.AdminAuditLogs.CountAsync(cancellationToken) != 1 ||
                await db.DoctorAvailabilities.CountAsync(cancellationToken) != 50 ||
                await db.MedicalRecords.CountAsync(cancellationToken) != 40 ||
                await db.PatientClinicalFacts.CountAsync(cancellationToken) != 80 ||
                await db.PatientVitalSigns.CountAsync(cancellationToken) != 40 ||
                await db.Prescriptions.CountAsync(cancellationToken) != 20 ||
                await db.LabResults.CountAsync(cancellationToken) != 14)
                throw new InvalidOperationException("The synthetic clinical and availability seed counts did not match expectations; the database transaction was rolled back.");
            var migrations = await db.Database.GetAppliedMigrationsAsync(cancellationToken);
            var expectedMigrations = db.Database.GetMigrations();
            if (!migrations.SequenceEqual(expectedMigrations, StringComparer.Ordinal))
                throw new InvalidOperationException("EF migration history verification failed; the database transaction was rolled back.");

            await transaction.CommitAsync(cancellationToken);
            await transaction.DisposeAsync();
            await db.Database.ExecuteSqlRawAsync($"UPDATE dbo.[{StateTable}] SET Status = N'Complete', CompletedUtc = SYSUTCDATETIME(), MigrationCount = {{0}}, DepartmentCount = {{1}}, SpecialtyCount = {{2}}, DoctorCount = {{3}}, PatientCount = {{4}}, AppointmentCount = {{5}} WHERE Id = 1;",
                [migrations.Count(), seed.Departments, seed.Specialties, seed.Doctors, seed.Patients, seed.Appointments], cancellationToken);
            File.Delete(marker);
            logger.LogInformation("MediCore disposable database release verified: {MigrationCount} migrations, {DepartmentCount} departments, {SpecialtyCount} specialties, {DoctorCount} doctors, {PatientCount} patients, {AppointmentCount} appointments.", migrations.Count(), seed.Departments, seed.Specialties, seed.Doctors, seed.Patients, seed.Appointments);
        }
        catch (Exception ex)
        {
            // Never log exception text or connection details from a production connection.
            logger.LogError("MediCore disposable database release failed with {ExceptionType}; inspect sanitized platform diagnostics. Marker retained for controlled retry.", ex.GetType().Name);
            throw;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task<object?> ScalarAsync(HospitalDbContext db, string sql, CancellationToken ct)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        return await command.ExecuteScalarAsync(ct);
    }

    private static async Task EnsureOnlyExpectedTablesAsync(HospitalDbContext db, HashSet<string> expected, CancellationToken ct)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT s.name, t.name FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id WHERE t.is_ms_shipped = 0;";
        command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var schema = reader.GetString(0);
            var name = reader.GetString(1);
            if (!string.Equals(schema, "dbo", StringComparison.OrdinalIgnoreCase) ||
                (!expected.Contains(name) && !string.Equals(name, StateTable, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("An unrecognized table exists in the target database; refusing to delete any schema objects.");
        }
    }

    private static async Task DropApplicationSchemaAsync(HospitalDbContext db, CancellationToken ct)
    {
        var connection = db.Database.GetDbConnection();
        var transaction = db.Database.CurrentTransaction!.GetDbTransaction();
        var foreignKeys = new List<(string Schema, string Table, string Name)>();
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT s.name, t.name, fk.name FROM sys.foreign_keys fk JOIN sys.tables t ON fk.parent_object_id = t.object_id JOIN sys.schemas s ON s.schema_id = t.schema_id WHERE t.name <> @state;";
            var parameter = command.CreateParameter(); parameter.ParameterName = "@state"; parameter.Value = StateTable; command.Parameters.Add(parameter);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) foreignKeys.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        }
        foreach (var fk in foreignKeys)
            await ExecuteDdlAsync(db, $"ALTER TABLE {Quote(fk.Schema)}.{Quote(fk.Table)} DROP CONSTRAINT {Quote(fk.Name)};", ct);

        var tables = new List<(string Schema, string Name)>();
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT s.name, t.name FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id WHERE t.is_ms_shipped = 0 AND t.name <> @state;";
            var parameter = command.CreateParameter(); parameter.ParameterName = "@state"; parameter.Value = StateTable; command.Parameters.Add(parameter);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) tables.Add((reader.GetString(0), reader.GetString(1)));
        }
        foreach (var table in tables)
            await ExecuteDdlAsync(db, $"DROP TABLE {Quote(table.Schema)}.{Quote(table.Name)};", ct);
    }

    private static async Task ExecuteDdlAsync(HospitalDbContext db, string sql, CancellationToken ct)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task VerifySchemaAsync(HospitalDbContext db, HashSet<string> expectedTables, CancellationToken ct)
    {
        var connection = db.Database.GetDbConnection();
        var transaction = db.Database.CurrentTransaction!.GetDbTransaction();
        var actualTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT t.name FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id WHERE s.name = N'dbo' AND t.is_ms_shipped = 0 AND t.name <> @state;";
            var parameter = command.CreateParameter(); parameter.ParameterName = "@state"; parameter.Value = StateTable; command.Parameters.Add(parameter);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) actualTables.Add(reader.GetString(0));
        }
        if (!expectedTables.SetEquals(actualTables)) throw new InvalidOperationException("The created SQL table set does not match the current EF Core model.");

        var actualIndexes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var actualForeignKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT i.name FROM sys.indexes i JOIN sys.tables t ON t.object_id = i.object_id WHERE i.name IS NOT NULL AND t.name <> @state; SELECT fk.name FROM sys.foreign_keys fk;";
            var parameter = command.CreateParameter(); parameter.ParameterName = "@state"; parameter.Value = StateTable; command.Parameters.Add(parameter);
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) actualIndexes.Add(reader.GetString(0));
            await reader.NextResultAsync(ct);
            while (await reader.ReadAsync(ct)) actualForeignKeys.Add(reader.GetString(0));
        }
        var modelIndexes = db.Model.GetEntityTypes().SelectMany(entity => entity.GetIndexes()).Select(index => index.GetDatabaseName()).Where(name => name is not null).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var modelForeignKeys = db.Model.GetEntityTypes().SelectMany(entity => entity.GetForeignKeys()).Select(key => key.GetConstraintName()).Where(name => name is not null).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!modelIndexes.IsSubsetOf(actualIndexes) || !modelForeignKeys.IsSubsetOf(actualForeignKeys))
            throw new InvalidOperationException("Created SQL indexes or foreign keys do not match the current EF Core model.");
    }

    private static string Quote(string identifier) => "[" + identifier.Replace("]", "]]", StringComparison.Ordinal) + "]";
}
