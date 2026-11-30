# Authentication implementation

## Patient account lifecycle

`POST /api/User/register` validates patient registration, creates a Patient-role user and linked patient profile in one transaction, stores a hashed verification challenge, and sends the code through the configured provider. The database enforces unique normalized email. Newly registered accounts cannot receive a JWT until verification succeeds.

`POST /api/User/verify-email` consumes a valid six-digit code. `POST /api/User/resend-verification` uses the 60-second cooldown. Codes expire after ten minutes and allow five invalid attempts. Their hashes use ASP.NET Core Identity's `PasswordHasher<T>`; codes are generated with a cryptographic random number generator.

`POST /api/User/login` accepts email and password. Existing provisioned staff users may continue to use their existing username at the API boundary during transition. `POST /api/User/forgot-password` sends a reset code only to a verified email and returns the same generic success text for unknown accounts. `POST /api/User/reset-password` consumes a one-time code and stores only the new password hash.

All public auth endpoints share a ten-request-per-minute in-process IP rate-limit policy. A persistent verification row tracks per-code attempts and resend time. For a multi-instance deployment, move the IP limiter to a distributed store and confirm reverse-proxy client IP forwarding is configured; the current limiter is per process.

## Email configuration

Development can use the local console delivery mode (`Email:DevelopmentMode=Console`): the OTP is printed to the developer's local console and is never emitted by this path outside Development. Production ignores that mode and requires SMTP host, port, sender, and TLS. SMTP credentials are provided from environment/user-secrets configuration only. Missing provider settings return HTTP 503; the account/challenge remain pending so delivery can be retried after the 60-second cooldown.

Required production environment keys:

- `Email__From`
- `Email__Smtp__Host`
- `Email__Smtp__Port`
- `Email__Smtp__Username` and `Email__Smtp__Password` when required by the SMTP provider

No production email delivery has been verified in this checkout because provider credentials are not available to this implementation session.

## Initial Admin provisioning

There is no public Admin registration route. To provision the first Admin, configure `BootstrapAdmin__Email` and `BootstrapAdmin__Password` through the host's protected environment/secrets store. Use a unique password of at least 16 characters containing letters and digits; do not put either value in checked-in settings files. On startup, the service creates an active, verified Admin only when the database has no Admin already. It refuses to promote an email/username already assigned to a non-Admin user. Remove these bootstrap values after the first successful startup. The Admin API itself requires the JWT role `Admin`.

The schema must already be migrated before enabling bootstrap, because the bootstrap writes to the new account and audit columns. The migrations are `20261130125236_AddPatientEmailVerification`, `20261130151206_AddAdminManagement`, `20261130155759_AddPatientClinicalProfile`, and `20261130160247_AddDoctorAvailability`. For a deliberate local/dev migration, review the target connection first, then run `dotnet ef database update --project Hospital.API --startup-project Hospital.API`; never point this command at production as part of application startup or CI. These migrations add authentication/admin fields and clinical/scheduling tables. Rolling them back can drop user verification, audit, medical history, vital signs, availability, and time-off data. Back up and review the target database before any rollback; do not roll back where those fields contain needed data.

## Data migration and sessions

`AddPatientEmailVerification` is an additive migration. Existing user rows are marked verified by the migration's default to preserve existing provisioned accounts; new registrations explicitly write `EmailVerified=false`. The migration has not been applied to any database. Review and apply only against the intended environment.

JWTs are stateless and remain usable until expiry after browser logout. Password reset does not revoke already-issued access tokens. JWTs should remain short-lived; adding immediate revocation requires a server-side session/version check or a token denylist.
