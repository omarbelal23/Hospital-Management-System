using Hospital.DemoSeeder;
using Hospital.Domain.Entities;
using Hospital.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

if (args.Length != 1 || args[0] is not ("seed" or "reset"))
{
    Console.Error.WriteLine("Usage: dotnet run --project Hospital.DemoSeeder -- seed|reset");
    return 2;
}

var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
var connectionString = Environment.GetEnvironmentVariable("MEDICORE_DEMO_CONNECTION");
var resetConfirmed = Environment.GetEnvironmentVariable("MEDICORE_DEMO_RESET_CONFIRM") == "DELETE-MEDICORE-DEMO-DATABASE";
try { DemoDatabaseGuard.Validate(environment, connectionString, args[0] == "reset", resetConfirmed); }
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine($"Refusing to run: {ex.Message}");
    return 3;
}
if (args[0] == "reset" && !resetConfirmed)
{
    Console.Error.WriteLine("Refusing reset: set MEDICORE_DEMO_RESET_CONFIRM=DELETE-MEDICORE-DEMO-DATABASE to confirm dropping this demo-only database.");
    return 3;
}

var options = new DbContextOptionsBuilder<HospitalDbContext>().UseSqlServer(connectionString, provider => provider.MigrationsAssembly("Hospital.API")).Options;
try
{
    await using var db = new HospitalDbContext(options);
    if (args[0] == "reset") await db.Database.EnsureDeletedAsync();
    var pending = await db.Database.GetPendingMigrationsAsync();
    if (pending.Any()) await db.Database.MigrateAsync();
    var result = await DemoDataSeeder.SeedAsync(db, new PasswordHasher<User>());
    Console.WriteLine($"Demo dataset ready: {result.Departments} departments, {result.Specialties} specialties, {result.Doctors} doctors, 40 synthetic patients, {result.Appointments} appointments.");
    Console.WriteLine("Medical records, clinical facts, vital signs, prescriptions and laboratory results were linked to synthetic patient accounts.");
    if (result.GeneratedPassword is not null)
    {
        Console.WriteLine("Development-only demo account password (shown once; save locally): " + result.GeneratedPassword);
        Console.WriteLine("Accounts: admin@medicore.example.test; doctor01-doctor10@medicore.example.test; patient01-patient40@medicore.example.test");
    }
    else if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("MEDICORE_DEMO_PASSWORD")))
        Console.WriteLine("Demo account credentials were supplied via MEDICORE_DEMO_PASSWORD and were not printed.");
    else Console.WriteLine("Existing demo account credentials were left unchanged.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Demo command failed ({ex.GetType().Name}). Review local demo database access and migration state.");
    return 1;
}
