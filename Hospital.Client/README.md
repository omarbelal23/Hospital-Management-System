# Hospital Client

A separate React dashboard for the existing Hospital ASP.NET Core API. The client uses the API as the source of truth for authentication, roles, patient and doctor records, search, filters, pagination, sorting, and care relationships. It does not contain mock records or a parallel data store.

## Stack

- React and JavaScript with Vite
- React Router for routes
- Axios for the API client and bearer-token interceptor
- Lucide React for interface icons
- Plain organized CSS in `src/styles`

## Run locally

1. Configure the backend database connection and a fresh JWT signing key using .NET user secrets. The old key was removed from `appsettings.json` and must not be reused.

   ```powershell
   dotnet user-secrets set "Jwt:Key" "<fresh random secret of at least 32 bytes>" --project Hospital.API/Hospital.API.csproj
   ```

2. Start the API with its HTTPS profile from the Hospital solution root:

   ```powershell
   dotnet run --project Hospital.API/Hospital.API.csproj --launch-profile https
   ```

3. In `Hospital.Client`, copy `.env.example` to `.env` if you need to change the API URL. The default Vite proxy target is `http://localhost:5136`, matching the API's default `http` launch profile. If you run the `https` profile, set `VITE_API_PROXY_TARGET=https://localhost:7029`.

4. Install and start the frontend:

   ```powershell
   npm install
   npm run dev
   ```

Open the local URL printed by Vite. To create a production bundle, run `npm run build`. Vercel should use `Hospital.Client` as its root directory; `vercel.json` enables direct-link and refresh routing. Set the build-time variable `VITE_API_BASE_URL` to the complete HTTPS API URL including `/api`, for example `https://<api-host>/api`. `VITE_API_PROXY_TARGET` is used only by the local Vite development server and is not a production API setting. Add the deployed Vercel origin to the API's `Cors:AllowedOrigins` allowlist.

See the repository's `DEPLOYMENT-READINESS-REPORT.md` for API hosting, environment variables, database migration steps, security limitations, and the free-tier constraints.

Run the role-routing checks with `npm test`.

## Roles and accounts

The API allows anonymous login and registration. Registration creates a `Patient` account and does not issue a token. After login, Doctor accounts land on `/dashboard`; Patient accounts land on `/patient`, which explains that this is a staff portal and provides the role instructions in Arabic. The patient and doctor management pages remain restricted to Doctor accounts by both the frontend route guards and the backend. This client intentionally does not provide role assignment.

The access token is kept in `sessionStorage`, attached by the Axios interceptor, and cleared when the API returns 401. A 403 keeps the session and shows the role access page. Client-side role checks only control navigation; the API remains authoritative.

## Pages

- **Overview:** actual patient, doctor, adult-patient, adult-care, and care-link responses. There is no stats endpoint, so displayed counts are derived from those live responses. The API supplies no creation timestamps, so the page does not label records as recent.
- **Patients:** API pagination, name search, adult filter, age/name sort, details, create/update, delete confirmation, and doctor assignment from real doctor records.
- **Doctors:** API pagination, name search, doctors linked to adult patients, doctors with patient links, name sort, details, create/update, and delete confirmation.
- **Care relationships:** the existing `with-patients` response, including its limited patient summary DTO.
- **Login and registration:** use the existing anonymous authentication endpoints and exact response/request contracts.

See [API-INTEGRATION.md](./API-INTEGRATION.md) for the complete route, DTO, authorization, and coverage table.

## API connectivity

Local development uses the Vite proxy to avoid adding CORS or other changes to the existing backend. For a separate production origin, use a same-origin reverse proxy or have the backend owner configure an explicit CORS policy. No backend endpoint or database changes are part of this frontend.
