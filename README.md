# MediCore

**MediCore — Hospital Management & Patient Care Platform**

**Live demo:** https://hospital-management-omar.runasp.net

## Screenshots

Public pages you can open without an account:

- [Sign-in page](https://hospital-management-omar.runasp.net/login)
- [Patient registration](https://hospital-management-omar.runasp.net/register)
- [Privacy notice](https://hospital-management-omar.runasp.net/privacy)

The demo holds only test data.

MediCore is a healthcare operations application built with ASP.NET Core Web API, EF Core, SQL Server, and a React 19/Vite client. The current codebase uses a Clean Architecture split across `Hospital.Domain`, `Hospital.Application`, `Hospital.Infrastructure`, and `Hospital.API`.

## Current capabilities

- JWT login with role claims and server-enforced authorization.
- Email/password patient enrollment with hashed, expiring verification codes and password-reset codes.
- Admin management of doctors, departments, specialties, patients, appointments, and audit events.
- Patient personal and clinical profiles, appointments, medical history, prescriptions, laboratory results, vital signs, and notifications backed by the API.
- Doctor appointment workspace, clinical documentation, weekly availability, and unavailable periods.
- EF Core migrations are kept in `Hospital.API/Migrations`.
- Health endpoint at `/health`.

The UI must not be treated as the security boundary: API authorization and patient ownership checks are authoritative. Patient registration and medical workflows should be validated against the server before deployment.

## Local setup

1. Install the .NET 10 SDK, Node.js 22, and SQL Server.
2. Configure database connection, JWT key, exact CORS origins, and allowed hosts using user secrets or environment variables. Do not commit secrets.
3. From the repository root, run `dotnet restore Hospital.API.slnx` and `dotnet run --project Hospital.API`.
4. In `Hospital.Client`, run `npm ci` and `npm run dev`.

The API requires `Jwt:Key` (at least 32 bytes), `Jwt:Issuer`, `Jwt:Audience`, `Jwt:DurationInMinutes`, and `Cors:AllowedOrigins`. Outside Development, configure `AllowedHosts` explicitly.

### Email verification and recovery

New patient registrations require a unique email, a patient profile, privacy consent, and email verification before login. Codes expire after ten minutes, permit five attempts, and have a 60-second resend cooldown. Public authentication endpoints are rate-limited to ten requests per minute per client IP. Existing provisioned users remain active when the schema migration is applied; legacy staff sign-in by their existing username remains supported at the API level.

For local development, configure `Email:DevelopmentMode=Console` using `dotnet user-secrets set "Email:DevelopmentMode" "Console"`. This sends no email; it writes the local testing code to the development console only. Never enable this mode in production. Production email uses TLS SMTP configuration supplied outside source control: `Email__From`, `Email__Smtp__Host`, `Email__Smtp__Port`, and, when required by the provider, `Email__Smtp__Username` and `Email__Smtp__Password`. If provider settings are absent, email operations return HTTP 503 and do not claim delivery.

The schema migrations are not applied automatically by the API. Review them and apply only to the intended environment after taking a recoverable backup.

### Synthetic demo database

`Hospital.DemoSeeder` creates an isolated synthetic demo dataset: 10 departments and specialties, 10 doctors, 40 patients, and related visits, histories, vital signs, prescriptions, lab results, schedules, and appointments. All demo emails use `example.test`; phone numbers use the reserved North American 555-0100 range. The tool creates only hashed-password demo identities and outputs a randomly generated development password once on its first seed, unless `MEDICORE_DEMO_PASSWORD` is supplied.

Run commands only from a local SQL Server and a dedicated database whose name begins `MediCoreDemo_`. The tool also requires `ASPNETCORE_ENVIRONMENT=Development` or `Demo`, an explicit `MEDICORE_DEMO_CONNECTION`, and refuses remote servers or other database names. It applies pending migrations only to that guarded demo database.

PowerShell example:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:MEDICORE_DEMO_CONNECTION = 'Server=localhost\MSSQLSERVER02;Database=MediCoreDemo_local;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=true'
dotnet run --project Hospital.DemoSeeder -- seed
```

The seed command is idempotent. It prints demo emails and (only when newly generated) the one-time development password in the local terminal; do not paste that output into chat or commit it. To reset and recreate **only that local demo database**, set the explicit confirmation value and run `reset`:

```powershell
$env:MEDICORE_DEMO_RESET_CONFIRM = 'DELETE-MEDICORE-DEMO-DATABASE'
dotnet run --project Hospital.DemoSeeder -- reset
Remove-Item Env:MEDICORE_DEMO_RESET_CONFIRM
```

Reset drops and recreates the named demo database, reapplies migrations, then reseeds it. Never point this utility at the application or production database.

Run the local end-to-end browser suite with `pwsh -NoProfile -File scripts/run-demo-e2e.ps1`. It resets only `MediCoreDemo_e2e`, generates an ephemeral demo password in-process, starts the API and Vite locally, and runs Playwright Chromium workflows for patient booking, doctor documentation, Admin doctor creation, and password visibility. Set `MEDICORE_DEMO_SERVER` to a different **local** SQL Server instance if needed; the seeder's database/host safeguards still apply.

JWT sessions are stateless: client logout removes the token from browser session storage, but an already issued token remains valid until its configured expiry. Password reset does not revoke other issued tokens; use a shorter JWT duration if that exposure window is not acceptable.

## Quality checks

- Backend: `dotnet build Hospital.API.slnx` and `dotnet test Hospital.API.slnx`.
- Frontend: from `Hospital.Client`, `npm test` and `npm run build`.
- GitHub Actions runs these restore/build/test and client checks on pushes to `main` and pull requests.
- Auth behavior and provider setup: see [`AUTHENTICATION.md`](AUTHENTICATION.md).

## Deployment

Configure production connection strings, JWT, allowed-host, CORS, and SMTP settings in MonsterASP's protected environment settings. Review and back up before applying pending EF migrations through a separate maintenance operation; the workflow never applies migrations. The MonsterASP workflow runs after successful `Build and test` on `main`, but deploys only when repository variables `MONSTERASP_DEPLOY_ENABLED`, `PRODUCTION_MIGRATIONS_READY`, and `PRODUCTION_CONFIGURATION_READY` are all set to `true`. Add repository secrets `WEBSITE_NAME`, `SERVER_COMPUTER_NAME`, `SERVER_USERNAME`, and `SERVER_PASSWORD` from the MonsterASP Web Deploy settings. The workflow builds/tests both projects, stages the SPA under the API's `wwwroot`, publishes through Web Deploy, and checks `/health`. It does not run when the readiness flags are absent. See [MonsterASP deployment setup](DEPLOYMENT.md) for the production gates.

Production URL currently configured by the owner: https://hospital-management-omar.runasp.net
## Repository structure

```text
Hospital.API/             ASP.NET Core API and EF Core migrations
Hospital.Application/     DTOs, application services, and abstractions
Hospital.Domain/          Domain entities
Hospital.Infrastructure/  EF Core, repositories, and security integrations
Hospital.Client/          React 19 and Vite frontend
Hospital.Tests/           xUnit backend tests
Hospital.DemoSeeder/      Guarded synthetic demo database utility
```

## Clone

```bash
git clone https://github.com/omarbelal23/Hospital-Management-System.git
cd Hospital-Management-System
```

The project is maintained as **MediCore**. For local configuration and migration safety, follow the setup and deployment instructions above rather than applying schema changes to an unspecified database.

## Maintainer

Omar Belal — [@omarbelal23](https://github.com/omarbelal23)
