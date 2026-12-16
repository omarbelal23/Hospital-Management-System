# Production deployment

## Current hosting address and custom domains

The current canonical address is `https://medicore-clinic.runasp.net/`. The earlier address, `https://hospital-management-omar.runasp.net/`, is kept temporarily as a fallback on the same database and is retired once a deploy to the canonical address has been verified. The client metadata and social preview use that address. MonsterASP's current help says a custom domain can be attached only to a Premium website, requires a separately registered domain, and needs its own HTTPS certificate. No purchase, DNS change, or hosting account change has been made. Check the site's current plan in the MonsterASP control panel before enabling the custom-domain flow.

## CI and gated deployment

`.github/workflows/ci.yml` runs .NET restore/build/test and client install/test/build for pull requests and pushes to `main`.

`.github/workflows/deploy-monsterasp.yml` listens for a successful `Build and test` run on `main`, then independently restores, tests, builds, stages the Vite assets in the API publish directory, publishes the API, invokes MonsterASP's documented Web Deploy GitHub Action, and checks `/health`.

Deployment remains disabled for both automatic and manual runs until all three repository Actions variables are deliberately configured as `true`:

- `MONSTERASP_DEPLOY_ENABLED`
- `PRODUCTION_MIGRATIONS_READY`
- `PRODUCTION_CONFIGURATION_READY`

The production application also needs the usual protected environment settings for the SQL connection, JWT, allowed hosts, exact CORS origin, and a configured email provider. Two further settings identify the database this deployment is allowed to touch, and they replace the values that used to be compiled into `Program.cs`:

- `Release__ExpectedDatabaseName` — the hosted catalog name.
- `Release__ExpectedServerName` — the hosted SQL endpoint (the `tcp:` prefix and `,1433` suffix are accepted).

The forward-migration guard and `/health/release-preflight` both compare the live connection against these values. With them unset, no target is considered authorized and the preflight reports `databaseIdentityVerified: false`, which fails the deployment check by design. For zero-budget Gmail SMTP, set `Email__Provider=GmailSmtp`, `Email__Gmail__Username`, `Email__Gmail__AppPassword`, `Email__From` (the same Gmail address), and `Email__PublicAppUrl`. App Passwords require eligible Google account settings and Gmail limits/restrictions apply. Resend remains available with an authenticated custom sender domain and its API key. Apply and back up the reviewed migrations manually before setting the migration readiness variable. Automatic CI-triggered deployments never apply migrations; a manual dispatch can request the guarded forward-only migration marker only after all three readiness gates are true and the operator explicitly selects that input. Keep deployment secrets in repository Actions secrets, not files or chat:

- `WEBSITE_NAME` (site name from the Deploy card)
- `SERVER_COMPUTER_NAME` (Web Deploy host, port 8172)
- `SERVER_USERNAME` (Web Deploy login)
- `SERVER_PASSWORD` (Web Deploy password)

These values are available from the website's MonsterASP Deploy page after Web Deploy has been enabled (Control Panel -> Websites -> your site -> Deploy -> Visual Studio access -> enable WebDeploy). MonsterASP's own GitHub Actions guide documents the same four values with the same names, so the workflow matches the host's supported method: Web Deploy on TCP 8172, driven by `msdeploy.exe` on a Windows runner. `SERVER_COMPUTER_NAME` must be the host:port form the panel shows, and `WEBSITE_NAME` the site name from the same card. The workflow deploys only after successful CI and the readiness gates; it does not run while any gate is missing, including for manual dispatch. At the latest deployment audit, GitHub exposed the names of all four repository secrets, but their values are intentionally unreadable and their validity or WebDeploy enablement cannot be confirmed without a deployment attempt. None of the three required repository Actions variables was configured, so the deployment job was skipped. Do not set the migration or configuration readiness variables until the production database, backup, and hosting configuration have been verified.

## Production rollout checklist

1. Review all pending migrations (`20261130125236_AddPatientEmailVerification`, `20261130151206_AddAdminManagement`, `20261130155759_AddPatientClinicalProfile`, and `20261130160247_AddDoctorAvailability`) and take a recoverable database backup.
2. Apply the pending migrations to the intended production database during a planned maintenance window, then verify the schema and data. The current code adds patient email verification, admin management, patient clinical profile tables/fields, and doctor availability/time-off tables.
3. Configure production SQL, JWT, host, CORS, one supported email provider, and Admin-bootstrap settings in MonsterASP. Remove one-time bootstrap values after creating the initial Admin.
4. Enable Web Deploy and add the four repository secrets above.
5. Set the three repository readiness variables only after checking the live host configuration and migration state.
6. Confirm the deployment workflow completed and the public `/health` endpoint returned `status=ok`.

The workflow does not automatically execute database migrations. JWT logout clears the browser's token; tokens already issued remain valid until their configured expiry unless the account is disabled, which the API checks on authenticated requests.
