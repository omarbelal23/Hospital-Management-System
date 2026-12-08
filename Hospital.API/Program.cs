using System.Text;
using System.Threading.RateLimiting;
using Hospital.API.Middlewares;
using Hospital.Application;
using Hospital.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Hospital.Infrastructure.Data;
using Hospital.Infrastructure.Seeding;
using Hospital.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
var tokenDuration = builder.Configuration.GetValue<int?>("Jwt:DurationInMinutes");
var allowedHosts = builder.Configuration["AllowedHosts"];
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length == 0 && builder.Environment.IsDevelopment())
    allowedOrigins = ["http://localhost:5173", "http://127.0.0.1:5173"];
if (allowedOrigins.Length == 0)
    throw new InvalidOperationException("Configure Cors:AllowedOrigins with the exact frontend origin(s) before starting outside Development.");
if (!builder.Environment.IsDevelopment() &&
    (string.IsNullOrWhiteSpace(allowedHosts) || allowedHosts.Split(';').Any(host => host.Trim() == "*")))
    throw new InvalidOperationException("Configure AllowedHosts with the API hostname(s) before starting outside Development.");
foreach (var origin in allowedOrigins)
{
    if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
        (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
        uri.AbsolutePath != "/" || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) ||
        !string.IsNullOrEmpty(uri.UserInfo))
        throw new InvalidOperationException("Cors:AllowedOrigins entries must be exact HTTP or HTTPS origins without a path, query, or credentials.");
}
allowedOrigins = allowedOrigins.Select(origin => new Uri(origin).GetLeftPart(UriPartial.Authority))
    .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Configure Jwt:Key with a secret of at least 32 bytes using user secrets or environment configuration.");
if (string.IsNullOrWhiteSpace(jwtIssuer) || string.IsNullOrWhiteSpace(jwtAudience) || tokenDuration is null or <= 0)
    throw new InvalidOperationException("Jwt:Issuer, Jwt:Audience, and a positive Jwt:DurationInMinutes must be configured.");

builder.Services.AddApplication();
// Run before BootstrapAdminHostedService, which assumes the Users table exists.
builder.Services.AddHostedService<DisposableDatabaseReleaseService>();
builder.Services.AddInfrastructure(builder.Configuration);
// The release seeder provisions the admin itself. Only retain legacy bootstrap behavior during that guarded release.
if (File.Exists(Path.Combine(builder.Environment.ContentRootPath, ".medicore-disposable-rebuild")))
    builder.Services.AddHostedService<BootstrapAdminHostedService>();
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var subject = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(subject, out var userId)) { context.Fail("The access token has no valid user id."); return; }
            var db = context.HttpContext.RequestServices.GetRequiredService<HospitalDbContext>();
            if (!await db.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.IsActive, context.HttpContext.RequestAborted))
                context.Fail("The account is inactive or no longer exists.");
        }
    };
});
builder.Services.AddAuthorization(options => options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("public-auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

var app = builder.Build();
app.UseMiddleware<ExceptionMiddleware>();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
// Cloud hosts terminate TLS at their ingress. Enforce HTTPS at that ingress in Production;
// local development uses Kestrel's HTTPS profile directly.
if (app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapGet("/health/release-preflight", async (IConfiguration configuration, HospitalDbContext db, CancellationToken cancellationToken) =>
{
    var configuredPassword = configuration["MEDICORE_DEMO_PASSWORD"] ?? configuration["BootstrapAdmin:Password"];
    var targetConfigured = DisposableDatabaseTarget.IsExactTarget(configuration.GetConnectionString("DefaultConnection"));
    var databaseConnectionSucceeded = false;
    var databaseNameMatched = false;
    var sqlDataSourceMatched = false;
    var serverNameMatched = false;
    var databaseIdentityVerified = false;
    if (targetConfigured)
    {
        try
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
            databaseConnectionSucceeded = true;
            var sqlConnection = db.Database.GetDbConnection();
            sqlDataSourceMatched = DisposableDatabaseTarget.IsExactTarget(sqlConnection.DataSource, sqlConnection.Database);
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT DB_NAME(), CONVERT(nvarchar(128), SERVERPROPERTY('ServerName'));";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                databaseNameMatched = string.Equals(reader.GetString(0), "db83533", StringComparison.OrdinalIgnoreCase);
                serverNameMatched = string.Equals(reader.GetString(1), "db83533.databaseasp.net", StringComparison.OrdinalIgnoreCase);
                databaseIdentityVerified = sqlDataSourceMatched && databaseNameMatched;
            }
        }
        catch
        {
            databaseIdentityVerified = false;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
    var smtpUsername = configuration["Email:Smtp:Username"];
    var emailReady = !string.IsNullOrWhiteSpace(configuration["Email:From"]) &&
        !string.IsNullOrWhiteSpace(configuration["Email:Smtp:Host"]) &&
        int.TryParse(configuration["Email:Smtp:Port"], out var port) && port is > 0 and <= 65535 &&
        (string.IsNullOrWhiteSpace(smtpUsername) || !string.IsNullOrWhiteSpace(configuration["Email:Smtp:Password"]));
    return Results.Ok(new
    {
        status = "ok",
        authorizedDatabaseTargetConfigured = targetConfigured,
        databaseConnectionSucceeded,
        databaseNameMatched,
        sqlDataSourceMatched,
        serverNameMatched,
        databaseIdentityVerified,
        demoPasswordConfigured = !string.IsNullOrWhiteSpace(configuredPassword) && configuredPassword.Length >= 16 && configuredPassword.Any(char.IsLetter) && configuredPassword.Any(char.IsDigit),
        emailProviderConfigured = emailReady
    });
}).AllowAnonymous().RequireRateLimiting("public-auth");
app.MapGet("/health/ready", async (HospitalDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync(cancellationToken) ||
            (await db.Database.GetPendingMigrationsAsync(cancellationToken)).Any() ||
            !await db.Users.AsNoTracking().AnyAsync(user => user.Role == "Admin" && user.IsActive, cancellationToken) ||
            await db.Doctors.AsNoTracking().CountAsync(cancellationToken) != 10 ||
            await db.Patients.AsNoTracking().CountAsync(cancellationToken) != 40 ||
            await db.Appointments.AsNoTracking().CountAsync(cancellationToken) != 40 ||
            await db.DoctorAvailabilities.AsNoTracking().CountAsync(cancellationToken) != 50 ||
            await db.MedicalRecords.AsNoTracking().CountAsync(cancellationToken) != 40 ||
            await db.PatientClinicalFacts.AsNoTracking().CountAsync(cancellationToken) != 80 ||
            await db.PatientVitalSigns.AsNoTracking().CountAsync(cancellationToken) != 40 ||
            await db.Prescriptions.AsNoTracking().CountAsync(cancellationToken) != 20 ||
            await db.LabResults.AsNoTracking().CountAsync(cancellationToken) != 14)
            return Results.Json(new { status = "not_ready" }, statusCode: StatusCodes.Status503ServiceUnavailable);
        return Results.Ok(new { status = "ok" });
    }
    catch
    {
        return Results.Json(new { status = "not_ready" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).AllowAnonymous();
app.MapControllers();
// The SPA document is public; frontend route guards enforce signed-in page access.
app.MapFallbackToFile("index.html").AllowAnonymous();
app.Run();
