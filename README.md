# MediCore

**Hospital management and patient care platform.** Appointments, patient records, clinical notes, prescriptions and lab results in one workspace, for administrators, doctors and patients.

[![Build and test](https://github.com/omarbelal23/Hospital-Management-System/actions/workflows/ci.yml/badge.svg)](https://github.com/omarbelal23/Hospital-Management-System/actions/workflows/ci.yml)

**Live demo:** https://medicore-clinic.runasp.net

![MediCore sign-in page](docs/screenshots/login.png)

## Try the demo

The hosted demo runs on synthetic data: no real patients, and nothing entered there is private.

| Role | Email | Password |
| --- | --- | --- |
| Doctor | `ahmed.elshazly@example.com` | `MediCoreDemo#2026` |
| Patient | `hassan.elsayed@example.com` | `MediCoreDemo#2026` |

Both accounts sign in at https://medicore-clinic.runasp.net/login. Admin access is deliberately not published as a demo login; the admin side is covered by the API and by the tests, and the demo data is visible through the doctor and patient accounts.

## Screenshots

| Patient portal | Booking a visit |
| --- | --- |
| ![Patient overview](docs/screenshots/patient-overview.png) | ![Book an appointment](docs/screenshots/book-appointment.png) |

| Doctor workspace | Clinical record |
| --- | --- |
| ![Doctor schedule and appointments](docs/screenshots/doctor-workspace.png) | ![Patient chart](docs/screenshots/patient-chart.png) |

<p align="center">
  <img src="docs/screenshots/mobile-patient.png" width="300" alt="Patient portal on a phone" />
  <img src="docs/screenshots/mobile-login.png" width="300" alt="Sign in on a phone" />
</p>

## What it does

**Administrators** manage doctors, departments, specialties, patients and appointments, and see an audit trail of admin actions. Deleting a department or specialty is blocked while active doctors still belong to it, and the error names the count.

**Doctors** get their own workspace: the appointments assigned to them, the patient's clinical chart, prescription and lab-result entry, weekly working hours, and time off. Appointment slots are generated from those hours in Cairo time.

**Patients** register with email verification, book and track appointments, and see their medical history, prescriptions, lab results, vital signs and notifications. Records are read-only to the patient; only the care team writes to them.

The API is the security boundary. Every endpoint checks the caller's role and, for patient data, that the record belongs to that patient. The client hides what a role cannot use, but hiding is never the control.

## Stack

| Layer | Technology |
| --- | --- |
| Backend | C# on .NET 10, ASP.NET Core Web API, EF Core, SQL Server |
| Auth | JWT bearer tokens with role claims, password hashing through ASP.NET Core Identity, email verification, two-step password reset with signed single-use tickets |
| Frontend | React 19 with Vite, plain CSS with design tokens, no UI framework |
| Tests | xUnit for the API, Playwright for end-to-end browser workflows, Vitest for the client |
| Delivery | GitHub Actions for build and test, Web Deploy to a Windows host, health and readiness endpoints for verification |

## Architecture

Clean Architecture, one project per layer:

```text
Hospital.Domain/          entities and enums, no dependencies
Hospital.Application/     DTOs, service interfaces and use cases
Hospital.Infrastructure/  EF Core DbContext, repositories, JWT, email providers
Hospital.API/             controllers, middleware, health checks, migrations
Hospital.Client/          React 19 + Vite single-page app
Hospital.Tests/           xUnit test suite
Hospital.DemoSeeder/      guarded synthetic demo data utility
```

Controllers stay thin and delegate to application services, which depend on interfaces rather than on EF Core. Swapping the email provider (Gmail SMTP or Resend) or the database is a configuration change, not a code change. [CLEAN-ARCHITECTURE.md](CLEAN-ARCHITECTURE.md) explains the boundaries in detail.

Two decisions worth knowing:

- **Time.** Doctor hours are clinic wall-clock time in `Africa/Cairo`. Appointments are stored as UTC instants and converted at the boundaries, and the API always serialises timestamps with an explicit `Z`, so a browser cannot shift a booking by the Cairo offset.
- **Booking under contention.** A slot is only offered if it is free when the request is submitted, and a rejected or cancelled appointment releases its slot again. Concurrency is handled in the database, not in the client.

## Run it locally

Prerequisites: .NET 10 SDK, Node.js 22, SQL Server.

```bash
git clone https://github.com/omarbelal23/Hospital-Management-System.git
cd Hospital-Management-System

dotnet restore Hospital.API.slnx
dotnet run --project Hospital.API
```

In a second terminal:

```bash
cd Hospital.Client
npm ci
npm run dev
```

The API needs `Jwt:Key` (32 bytes or more), `Jwt:Issuer`, `Jwt:Audience`, `Jwt:DurationInMinutes`, a `ConnectionStrings:HospitalDb` value and `Cors:AllowedOrigins` that lists the exact client origin. Keep them in .NET user secrets or environment variables, never in `appsettings.json`. Outside Development, set `AllowedHosts` explicitly.

Migrations are not applied automatically. Review them and apply them to the database you intend to use:

```bash
dotnet ef database update --project Hospital.Infrastructure --startup-project Hospital.API
```

For the demo dataset, `Hospital.DemoSeeder` creates a synthetic catalogue (departments, doctors, patients, appointments, clinical records) and refuses to run against anything that is not a local `MediCoreDemo_` database. [DATABASE_RELEASE.md](DATABASE_RELEASE.md) describes the guarded reseed and release path.

## Tests and CI

```bash
dotnet build Hospital.API.slnx
dotnet test Hospital.API.slnx
```

```bash
cd Hospital.Client
npm test
npm run build
```

GitHub Actions runs the same restore, build and test steps on every push to `main` and on every pull request. Deployment is a separate, gated workflow: it runs only after a green build and only when the production readiness variables are set, publishes over Web Deploy, and then checks the deployed `/health` endpoint before it reports success.

Health endpoints: `/health` for liveness, `/health/ready` for database connectivity and migration state, `/health/release-preflight` for the configuration checks the deployment gate needs.

## Documentation

- [AUTHENTICATION.md](AUTHENTICATION.md): roles, tokens, verification and password reset flows
- [CLEAN-ARCHITECTURE.md](CLEAN-ARCHITECTURE.md): layer boundaries and dependency rules
- [PATIENT-PORTAL-DOCUMENTATION.md](PATIENT-PORTAL-DOCUMENTATION.md): patient-facing workflows
- [DEPLOYMENT.md](DEPLOYMENT.md): hosting, configuration and the deployment gates
- [DATABASE_RELEASE.md](DATABASE_RELEASE.md): migrations, backups and the guarded demo reseed

## Maintainer

Omar Belal, [@omarbelal23](https://github.com/omarbelal23). Final-year IT student at October 6 Technological University, graduating 2027, and an ITI .NET Development graduate.
