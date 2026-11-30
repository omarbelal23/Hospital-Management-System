# Production deployment

## Current hosting address and custom domains

The current canonical address is `https://hospital-management-omar.runasp.net/`. The client metadata and social preview use that address. MonsterASP's current help says a custom domain can be attached only to a Premium website, requires a separately registered domain, and needs its own HTTPS certificate. No purchase, DNS change, or hosting account change has been made. Check the site's current plan in the MonsterASP control panel before enabling the custom-domain flow.

## CI and gated deployment

`.github/workflows/ci.yml` runs .NET restore/build/test and client install/test/build for pull requests and pushes to `main`.

`.github/workflows/deploy-monsterasp.yml` listens for a successful `Build and test` run on `main`, then independently restores, tests, builds, stages the Vite assets in the API publish directory, publishes the API, invokes MonsterASP's documented Web Deploy GitHub Action, and checks `/health`.

Deployment remains disabled until all three repository Actions variables are deliberately configured as `true`:

- `MONSTERASP_DEPLOY_ENABLED`
- `PRODUCTION_MIGRATIONS_READY`
- `PRODUCTION_CONFIGURATION_READY`

The production application also needs the usual protected environment settings for the SQL connection, JWT, allowed hosts, exact CORS origin, and SMTP. Apply and back up the reviewed migrations manually before setting the migration readiness variable. CI/CD never applies a migration. Keep deployment secrets in repository Actions secrets, not files or chat:

- `WEBSITE_NAME`
- `SERVER_COMPUTER_NAME`
- `SERVER_USERNAME`
- `SERVER_PASSWORD`

These values are available from the website's MonsterASP Deploy page after Web Deploy has been enabled. The workflow deploys only after successful CI and the readiness gates; it does not run while any gate is missing. At the latest deployment audit, GitHub exposed the names of all four repository secrets, but their values are intentionally unreadable and their validity or WebDeploy enablement cannot be confirmed without a deployment attempt. None of the three required repository Actions variables was configured, so the deployment job was skipped. Do not set the migration or configuration readiness variables until the production database, backup, and hosting configuration have been verified.

## Production rollout checklist

1. Review all pending migrations (`20261130125236_AddPatientEmailVerification`, `20261130151206_AddAdminManagement`, `20261130155759_AddPatientClinicalProfile`, and `20261130160247_AddDoctorAvailability`) and take a recoverable database backup.
2. Apply the pending migrations to the intended production database during a planned maintenance window, then verify the schema and data. The current code adds patient email verification, admin management, patient clinical profile tables/fields, and doctor availability/time-off tables.
3. Configure production SQL, JWT, host, CORS, SMTP, and Admin-bootstrap secrets in MonsterASP. Remove one-time bootstrap values after creating the initial Admin.
4. Enable Web Deploy and add the four repository secrets above.
5. Set the three repository readiness variables only after checking the live host configuration and migration state.
6. Confirm the deployment workflow completed and the public `/health` endpoint returned `status=ok`.

The workflow does not automatically execute database migrations. JWT logout clears the browser's token; tokens already issued remain valid until their configured expiry unless the account is disabled, which the API checks on authenticated requests.
