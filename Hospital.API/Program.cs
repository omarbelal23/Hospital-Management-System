using System.Text;
using System.Threading.RateLimiting;
using Hospital.API.Middlewares;
using Hospital.API.Health;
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
builder.Services.AddInfrastructure(builder.Configuration);
// A one-time marker enables only EF's forward migrations. It never drops or seeds data.
if (File.Exists(Path.Combine(builder.Environment.ContentRootPath, ForwardDatabaseMigrationHostedService.MarkerName)))
    builder.Services.AddHostedService<ForwardDatabaseMigrationHostedService>();
// The bootstrap is a no-op unless protected BootstrapAdmin credentials are present.
// Register it after any explicitly enabled forward migrations so its insert uses the current schema.
builder.Services.AddHostedService<Hospital.Infrastructure.Security.BootstrapAdminHostedService>();
builder.Services.AddControllers().AddJsonOptions(options =>
    // Every timestamp this API emits is UTC; write it with an explicit offset so browsers stop
    // reading a SQL Server DateTime as local time.
    options.JsonSerializerOptions.Converters.Add(new Hospital.API.Serialization.UtcDateTimeJsonConverter()));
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
app.UseMiddleware<SecurityHeadersMiddleware>();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
// Cloud hosts terminate TLS at their ingress. Enforce HTTPS at that ingress in Production;
// local development uses Kestrel's HTTPS profile directly.
if (app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
// The fallback authorization policy used to answer a missing asset with 401, which hid real
// 404s from the browser and from monitoring. A request for a file that is not there is not
// found; it is not a reason to ask anyone to sign in.
app.Use(async (context, next) =>
{
    if (context.GetEndpoint() is null && Path.HasExtension(context.Request.Path))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next(context);
});
app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapGet("/health/release-preflight", async (IConfiguration configuration, HospitalDbContext db, CancellationToken cancellationToken) =>
{
    // Anonymous, so it reports readiness only: no database name, endpoint, or password state.
    // The expected target comes from configuration, not from code.
    var expectedDatabase = configuration["Release:ExpectedDatabaseName"];
    var expectedServer = configuration["Release:ExpectedServerName"];
    var databaseIdentityVerified = false;
    if (DisposableDatabaseTarget.IsExactTarget(configuration.GetConnectionString("DefaultConnection"), expectedDatabase, expectedServer))
    {
        try
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
            var sqlConnection = db.Database.GetDbConnection();
            databaseIdentityVerified = DisposableDatabaseTarget.IsExactTarget(sqlConnection.DataSource, sqlConnection.Database, expectedDatabase, expectedServer);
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
    return Results.Ok(new
    {
        status = "ok",
        databaseIdentityVerified,
        emailProviderConfigured = Hospital.Infrastructure.Security.EmailProviderConfiguration.IsConfigured(configuration, app.Environment)
    });
}).AllowAnonymous().RequireRateLimiting("public-auth");
app.MapGet("/health/ready", async (HospitalDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync(cancellationToken);
        var hasPendingMigrations = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
        var emailProviderConfigured = Hospital.Infrastructure.Security.EmailProviderConfiguration.IsConfigured(
            app.Configuration, app.Environment);
        if (!DatabaseReadinessPolicy.IsReady(canConnect, hasPendingMigrations, emailProviderConfigured))
            return Results.Json(new { status = "not_ready" }, statusCode: StatusCodes.Status503ServiceUnavailable);
        return Results.Ok(new { status = "ok" });
    }
    catch
    {
        return Results.Json(new { status = "not_ready" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).AllowAnonymous();
app.MapControllers();
// An unknown API route is a 404, not the SPA document.
app.MapFallback("/api/{**rest}", () => Results.NotFound()).AllowAnonymous();
// The SPA document is public; frontend route guards enforce signed-in page access.
app.MapFallbackToFile("index.html").AllowAnonymous();
app.Run();
