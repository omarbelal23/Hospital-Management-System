# Patient Portal

## 1. Overview

The portal adds self-service patient profile, appointment, medical history, prescription, laboratory-result, and notification screens to the existing React client. Portal APIs authorize by JWT role and resolve the patient or doctor record from the authenticated user ID. A caller-supplied patient ID is never used to select the patient's own data.

The portal is backed by the SQL Server database configured as `ConnectionStrings:DefaultConnection`. The `AddPatientPortal` migration adds the portal tables and optional account-to-clinical-record links without recreating existing tables. `ReleaseRejectedAppointmentSlots` adds conflict lookup indexes and makes rejected/completed appointments release their slots. Both portal migrations were applied to the local `HospitalDB` during this task.

## 2. Implemented features

- Patient landing dashboard with real profile, upcoming and previous appointments, latest five clinical entries, prescriptions and lab results, plus unread notices.
- Patient profile enrollment and edits for name, age, gender, address and phone. The account binding, assigned doctor, and clinical records cannot be changed through this form.
- Patient doctor directory with name/specialty search.
- Appointment requests, status/history display, and cancellation of future pending requests.
- Serializable booking check for a 30-minute conflict window and a filtered unique index as a database-level exact-slot backstop.
- Patient read-only medical history and prescriptions.
- Patient laboratory-result listing and patient-scoped download of stored PDF/PNG/JPEG attachments (5 MB maximum).
- Stored notifications for appointment requests/status changes, new prescriptions, and laboratory updates; patients can mark a notice read.
- Doctor appointment listing/status changes and creation of medical entries, prescriptions, and laboratory results for patients assigned to that doctor.
- Patient/Doctor route separation in React and role authorization in the API. Existing Doctor management pages and API permissions remain in place.
- Logout removes the session token and auth context; login form state is recreated empty after logout/account switching.

## 3. Backend architecture and changed files

The backend follows Clean Architecture dependency direction: Domain has no project dependencies; Application depends on Domain and owns use cases, DTOs and repository/service abstractions; Infrastructure implements persistence, repositories, password hashing and JWT token creation; API hosts HTTP controllers, authentication configuration, middleware and EF migrations. Controllers delegate to Application services and do not access EF Core directly.

- `Hospital.Domain/Entities/`: core user, patient, doctor and patient-portal entities.
- `Hospital.Application/Abstractions/`: repository and service contracts.
- `Hospital.Application/Services/`: application use cases and business rules.
- `Hospital.Application/Dtos/`: API-facing request/response models and validation.
- `Hospital.Infrastructure/Data/HospitalDbContext.cs`: DbSets, entity configuration, links, indexes and foreign keys.
- `Hospital.Infrastructure/Repositories/`: EF Core implementations for application repository contracts.
- `Hospital.Infrastructure/Security/JwtTokenService.cs`: JWT creation; API validates tokens and configures authentication.
- `Hospital.API/Controllers/PatientPortalController.cs`: HTTP adapter for patient-owned portal operations.
- `Hospital.API/Controllers/DoctorPortalController.cs`: HTTP adapter for doctor portal operations.
- `Hospital.API/Migrations/`: EF Core migrations, retained in the API assembly and configured as the migrations assembly.
- `Hospital.API/Migrations/20261121155408_AddPatientPortal.cs` and its designer/snapshot: schema migration.
- `Hospital.Client/src/pages/PatientPortalPage.jsx`: patient dashboard and feature pages.
- `Hospital.Client/src/services/patientPortalApi.js`: portal HTTP integration.
- `Hospital.Client/src/routes/AppRoutes.jsx`, `src/layouts/AppShell.jsx`: patient navigation and guarded routes.
- `Hospital.Client/src/styles/global.css`: responsive patient views.

## 4. Frontend pages

Routes available to the Patient role:

| Route | Capability |
| --- | --- |
| `/patient` | Dashboard and latest records |
| `/patient/profile` | Create or edit permitted profile fields |
| `/patient/appointments` | Appointment list, statuses and eligible cancellation |
| `/patient/book` | Doctor search/list and appointment request |
| `/patient/history` | Read-only clinical entries |
| `/patient/prescriptions` | Read-only medication instructions |
| `/patient/labs` | Results and available file downloads |
| `/patient/notifications` | Stored notices and mark-as-read |

Doctor navigation stays on the existing `/dashboard`, `/patients`, `/doctors` and `/relationships` pages. Doctor appointment/clinical operations are API-backed but do not yet have dedicated Doctor UI screens.

## 5. API endpoints

All paths below are under `/api`. Request bodies use JSON unless marked multipart form. Responses are JSON except lab download. Standard validation returns 400; unauthorized/role failures are 401/403; missing records are 404; duplicate/conflicting operations are 409.

### Patient role (`[Authorize(Roles = "Patient")]`)

| Method and path | Request | Response / behavior |
| --- | --- | --- |
| `GET /patient-portal/dashboard` | None | Profile; upcoming/previous appointments; latest five medical entries, prescriptions and lab results; unread notices. 404 until profile exists. |
| `GET /patient-portal/profile` | None | Own profile and assigned-doctor summary. |
| `POST /patient-portal/profile` | `PatientProfileWriteDTO`: `name` (2–100), `age` (0–130), `gender` (1–30), optional `address` (≤300), optional validated `phoneNumber` | Creates the profile bound to the JWT user; duplicate is 409. `201`. |
| `PUT /patient-portal/profile` | Same DTO | Updates only permitted personal/contact fields. |
| `GET /patient-portal/doctors?search=` | Optional search over doctor name or specialty | Directory records `{ id, name, specialty }`. |
| `GET /patient-portal/appointments` | None | Own appointment history/statuses. |
| `POST /patient-portal/appointments` | `AppointmentCreateDTO`: `doctorId`, future ISO timestamp `startsAt`, optional `reason` ≤1000 | Creates `Pending` request; overlap conflict is 409; notification recorded. `201`. |
| `DELETE /patient-portal/appointments/{id}` | None | Cancels only the patient's future `Pending` request; otherwise 409. `204`. |
| `GET /patient-portal/medical-history` | None | Own read-only entries `{ recordType, description, recordedAt, doctorName }`. |
| `GET /patient-portal/prescriptions` | None | Own read-only medication/dosage/frequency/duration/date/prescriber. |
| `GET /patient-portal/lab-results` | None | Own results, status/date, summary, file-availability flag. |
| `GET /patient-portal/lab-results/{id}/download` | None | Own result attachment only; 404 if absent or owned by another patient. |
| `GET /patient-portal/notifications` | None | Own stored notices and read state. |
| `PATCH /patient-portal/notifications/{id}/read` | None | Marks only an owned notice as read. `204`. |

### Doctor role (`[Authorize(Roles = "Doctor")]`)

| Method and path | Request | Response / behavior |
| --- | --- | --- |
| `GET /doctor-portal/appointments` | None | Appointments for the doctor's explicitly linked doctor record, with patient name. |
| `PATCH /doctor-portal/appointments/{id}/status` | `AppointmentStatusDTO`: `status` in `Confirmed`, `Rejected`, `Completed`, `Cancelled` | Updates an appointment belonging to this doctor and not already terminal; creates a patient notice. |
| `POST /doctor-portal/patients/{patientId}/medical-history` | `MedicalRecordCreateDTO`: `recordType` (≤200), `description` (≤2000) | Adds a medical entry only for a patient assigned to this doctor. `201`. |
| `POST /doctor-portal/patients/{patientId}/prescriptions` | `PrescriptionCreateDTO`: `medication`, `dosage`, `frequency`, `duration` with DTO length limits | Adds a prescription for an assigned patient and records a notice. `201`. |
| `POST /doctor-portal/patients/{patientId}/lab-results` | Multipart fields `testName`, `status` (`Available`, `Pending`, `Abnormal`), optional `resultSummary`, optional PDF/PNG/JPEG `file` ≤5 MB | Saves result and optional attachment for an assigned patient; records a notice. `201`. |

### Existing routes retained

`POST /user/register` and `POST /user/login` remain anonymous registration/login; registration continues to assign only `Patient`. Existing `DoctorsController` routes (list/detail/create/update/delete/adult/search/with-patients/pagination/sorted) and `PatientsController` routes (list/detail/create/update/delete/adult/search/pagination/sorted) retain their existing Doctor-only authorization and DTOs. The patient-facing doctor directory is a separate, read-only query on the Patient-authorized portal controller; no existing staff endpoint was loosened.

## 6. Database changes and migration

`AddPatientPortal` adds `Appointments`, `MedicalRecords`, `Prescriptions`, `LabResults`, and `PatientNotifications`. It adds nullable `UserId` columns and filtered unique indexes to `Patients` and `Doctors` so a user can be explicitly associated with at most one clinical record. Existing rows remain nullable/unlinked. Appointment slots have a unique filtered `(DoctorId, StartsAt)` index. Clinical foreign keys use restrictive delete behavior so deleting a patient/doctor cannot silently cascade away medical history.

The migration was applied to the configured local `HospitalDB` with:

```powershell
dotnet ef database update --project Hospital.API\Hospital.API.csproj --startup-project Hospital.API\Hospital.API.csproj --context Hospital.Infrastructure.Data.HospitalDbContext
```

Neither portal migration drops or recreates existing patient/doctor tables. A database backup is still the operator's normal safeguard before applying schema changes in a non-development environment.

## 7. Authentication and privacy

- Every patient controller action requires the `Patient` JWT role and resolves `Users.Id` from `ClaimTypes.NameIdentifier`, then queries only the linked `Patients.UserId` row.
- No patient request DTO accepts `PatientId` as an ownership selector.
- Patient profile enrollment binds the newly created patient row to the current authenticated user. It cannot bind an existing unlinked patient row because the existing schema has no verified identity relationship; an administrator must make that association explicitly after identity verification.
- Doctors resolve their doctor record from the JWT user ID. They can change appointments assigned to their own doctor row and create records only for patients whose `DoctorId` is theirs.
- Doctor account registration remains unavailable. Public registration still assigns `Patient` only. Doctor-to-doctor-record binding is not exposed as a public endpoint; a hospital administrator/DBA must explicitly provision the `UserId` link after validating the staff identity.
- Patient routes do not permit writing diagnoses, prescriptions, lab results, appointment status, or assignment fields.
- HTTP 401 resets the client session and 403 is handled as forbidden; neither response changes API role grants.

## 8. Roles and account linking

Patient registration/login works with the existing User role claim. A Patient then creates a profile once using `/patient/profile`. For pre-existing unlinked clinical rows, use a verified administrative process to associate the correct `Patients.UserId`; do not infer identity by name, phone or username.

Doctor login requires a database row in `Users` with `Role = Doctor` and an explicit `Doctors.UserId` association. The current project has no administrator portal or account-linking endpoint, so initial Doctor account provisioning remains an administrative database operation. The API deliberately does not infer the link from matching text.

## 9. Run the application

Configure `ConnectionStrings:DefaultConnection` and JWT `Key` (at least 32 bytes), `Issuer`, `Audience`, and positive `DurationInMinutes` using user secrets or environment configuration. Then apply migrations and run:

```powershell
dotnet run --project Hospital.API\Hospital.API.csproj
cd Hospital.Client
npm install
npm run dev
```

The frontend API base URL follows `VITE_API_BASE_URL` or the Vite `/api` proxy. See `Hospital.Client/README.md` for the proxy port/profile details.

## 10. Verification performed

- Backend built successfully in a separate `Portal` configuration: 0 warnings, 0 errors.
- Frontend `npm run build`: passed.
- Frontend `npm test`: 6/6 role-routing tests passed.
- Ran the updated API on a separate local port and exercised patient registration/login/profile creation, real doctor directory, dashboard, booking, duplicate booking rejection (409), and patient-to-staff endpoint denial (403).
- Exercised an explicitly linked temporary Doctor account: Doctor login, own appointments, appointment status update, medical-history/prescription/lab-result writes; Doctor-to-patient-only endpoint was denied (403); unassigned patient write returned 404.
- A second Patient account returned no medical history, prescriptions or lab results belonging to the first account.
- The API database migrations completed successfully; the local database reports the original patient/doctor migrations plus Login, AddPatientPortal and ReleaseRejectedAppointmentSlots as applied.
- Cancellation returned 204 and the patient's appointment changed to `Cancelled`; booking an overlapping appointment with another doctor returned 409.
- Temporary integration-test clinical records and accounts were removed after verification.

### Database recovery incident during this task

While removing a generated migration, EF Core connected to local `HospitalDB` and rolled back the already-applied `Login` migration. That operation dropped the `Users` table. The Login schema and the new portal migration were then reapplied successfully, but the table was recreated empty. SQL Server reported no backup set and no recoverable user-table log records were available; existing user rows could not be restored. Existing `Patients` (34) and `Doctors` (12) rows remained. Users must be registered/provisioned again, and Doctor roles/links must be restored by the hospital administrator. This data loss is not represented as a successful test or as preserved account data.

## 11. Limitations

- No appointment availability calendar, clinic hours, configurable duration, or reminders exist. Requests are accepted for any future timestamp if the 30-minute conflict check passes; the Doctor must confirm/reject them.
- Notifications are persisted and polled by page loads; there is no real-time push, email, SMS, or background reminder service.
- Existing schema had no structured diagnosis, allergy, condition, or operation tables. Medical history currently records clinician-authored typed entries and descriptions; it does not claim structured history categories.
- Lab file storage is in SQL Server `varbinary(max)` and limited to 5 MB per file; larger/object storage is not configured.
- Doctor clinical operations are API-backed but have no dedicated Doctor frontend pages yet.
- There is no administrator UI for account-to-record binding. Existing unlinked clinical rows remain inaccessible to patient self-service until a verified administrator links them.
- No automated integration test project exists; API test results above were exercised against the local SQL Server and a temporary local API process.
