# Hospital API integration map

This map was prepared from the API controllers, DTOs, services, and authorization configuration. The pre-existing staff routes are retained. Patient self-service uses the new `/api/patient-portal` routes documented below; Doctor workflows use `/api/doctor-portal`.

## Authentication and access

- API base URL is configurable. Local Vite development proxies `/api` to `http://localhost:5136` (the default HTTP launch profile); use `https://localhost:7029` when running the HTTPS profile.
- `POST /api/User/login` and `POST /api/User/register` are anonymous.
- API fallback authorization requires authentication for any route without an explicit anonymous attribute. Existing staff controllers remain `Doctor`-only. Patient and Doctor portal controllers require their respective roles.
- Registration always creates a `Patient` role and does not return a token. Patient accounts land on the patient portal; Doctor accounts land on the existing management dashboard. Role enforcement remains on the API.
- Login returns `{ accessToken, tokenType }`. The client sends `Authorization: Bearer <accessToken>` and handles 401 by clearing the session and 403 by showing an access denied page. The API remains authoritative for authorization.
- The API has no pagination totals, realtime notifications, reminder scheduler, or public role/account-linking endpoint. Doctor account links require explicit administrator provisioning.

## Endpoint coverage

| Controller | Endpoint | HTTP Method | Frontend Page/Feature | Integration Status |
| --- | --- | --- | --- | --- |
| UserController | `/api/User/login` | POST | Login form and session creation | Integrated |
| UserController | `/api/User/register` | POST | Registration form; success returns to login | Integrated |
| PatientsController | `/api/Patients` | GET | Patient directory | Integrated |
| PatientsController | `/api/Patients/{id}` | GET | Patient detail drawer | Integrated |
| PatientsController | `/api/Patients` | POST | Add patient form | Integrated |
| PatientsController | `/api/Patients/{id}` | PUT | Edit patient form | Integrated |
| PatientsController | `/api/Patients/{id}` | DELETE | Confirmed patient deletion | Integrated |
| PatientsController | `/api/Patients/GetAdultPatients` | GET | Adult patient filter and dashboard metric | Integrated |
| PatientsController | `/api/Patients/search?name={name}` | GET | Patient search | Integrated |
| PatientsController | `/api/Patients/pagination?pageNumber={n}&pageSize={n}` | GET | Server-paged patient directory | Integrated |
| PatientsController | `/api/Patients/sorted` | GET | Age ascending, then name ascending patient view | Integrated |
| DoctorsController | `/api/Doctors` | GET | Doctor directory and dashboard metric | Integrated |
| DoctorsController | `/api/Doctors/{id}` | GET | Doctor details | Integrated |
| DoctorsController | `/api/Doctors` | POST | Add doctor form | Integrated |
| DoctorsController | `/api/Doctors/{id}` | PUT | Edit doctor form | Integrated |
| DoctorsController | `/api/Doctors/{id}` | DELETE | Confirmed doctor deletion | Integrated |
| DoctorsController | `/api/Doctors/GetAdultDoctors` | GET | Doctors with at least one patient aged 18+; dashboard metric | Integrated |
| DoctorsController | `/api/Doctors/search?name={name}` | GET | Doctor search | Integrated |
| DoctorsController | `/api/Doctors/with-patients` | GET | Care relationships view; only doctors with patients are returned | Integrated |
| DoctorsController | `/api/Doctors/pagination?pageNumber={n}&pageSize={n}` | GET | Server-paged doctor directory | Integrated |
| DoctorsController | `/api/Doctors/sorted` | GET | Name ascending doctor view | Integrated |
| PatientPortalController | `/api/patient-portal/dashboard` | GET | Patient dashboard with own real records | Integrated |
| PatientPortalController | `/api/patient-portal/profile` | GET | My profile | Integrated |
| PatientPortalController | `/api/patient-portal/profile` | POST | Enroll own linked profile | Integrated |
| PatientPortalController | `/api/patient-portal/profile` | PUT | Update allowed contact/personal fields | Integrated |
| PatientPortalController | `/api/patient-portal/doctors?search={term}` | GET | Doctor/specialty directory and booking selector | Integrated |
| PatientPortalController | `/api/patient-portal/appointments` | GET | My appointments and statuses | Integrated |
| PatientPortalController | `/api/patient-portal/appointments` | POST | Book appointment request | Integrated |
| PatientPortalController | `/api/patient-portal/appointments/{id}` | DELETE | Cancel eligible pending request | Integrated |
| PatientPortalController | `/api/patient-portal/medical-history` | GET | Read-only personal history | Integrated |
| PatientPortalController | `/api/patient-portal/prescriptions` | GET | Read-only prescriptions | Integrated |
| PatientPortalController | `/api/patient-portal/lab-results` | GET | Personal test results | Integrated |
| PatientPortalController | `/api/patient-portal/lab-results/{id}/download` | GET | Patient-scoped available file download | Integrated |
| PatientPortalController | `/api/patient-portal/notifications` | GET | Stored personal notifications | Integrated |
| PatientPortalController | `/api/patient-portal/notifications/{id}/read` | PATCH | Mark own notification read | Integrated |
| DoctorPortalController | `/api/doctor-portal/appointments` | GET | Doctor appointment queue (API; no Doctor page yet) | Integrated API; UI pending |
| DoctorPortalController | `/api/doctor-portal/appointments/{id}/status` | PATCH | Accept/reject/update appointment (API; no Doctor page yet) | Integrated API; UI pending |
| DoctorPortalController | `/api/doctor-portal/patients/{patientId}/medical-history` | POST | Add assigned patient's medical record (API; no Doctor page yet) | Integrated API; UI pending |
| DoctorPortalController | `/api/doctor-portal/patients/{patientId}/prescriptions` | POST | Add assigned patient's prescription (API; no Doctor page yet) | Integrated API; UI pending |
| DoctorPortalController | `/api/doctor-portal/patients/{patientId}/lab-results` | POST | Upload assigned patient's lab result (API; no Doctor page yet) | Integrated API; UI pending |

## Request and response contracts

### Authentication

- `LoginDTO`: `{ username: string, password: string }`. Username is required and 3–50 characters; password is required and 1–128 characters. Success: `{ accessToken: string, tokenType: "Bearer" }`. Invalid credentials: 401.
- `RegisterDTO`: `{ username: string, password: string }`. Username is required, 3–50 characters, and matches `^[\p{L}\p{N}._-]+$` (Arabic or Latin letters, numbers, dot, underscore, or hyphen; no spaces); password is required and 12–128 characters. Success: 201 with `{ message }`; duplicate username: 409. Registration does not log the user in.
- Login returns 200 on success. Invalid login returns 401. Registration returns 201 on success, 400 for DTO validation, and 409 when the username already exists.

### Patients

- `PatientWriteDTO` used for both create and update: `{ name: string, age: number, gender: string, address?: string|null, phoneNumber?: string|null, doctorId?: number|null }`. Name is required (2–100 characters); age 0–130; gender required (up to 30 characters); address up to 300 characters; phone is optional and must match the API regex when supplied; doctorId, when supplied, must be positive and refer to an existing doctor.
- `PatientDTO` response: `{ id, doctorId, name, age, gender, address, phoneNumber }`.
- Search requires a nonblank `name`; matching uses the API's SQL `LIKE` contains pattern. Empty results are returned as an empty array.
- Pagination accepts `pageNumber` >= 1 and `pageSize` 1–100. The response is a plain array with no total count.
- The `sorted` response is ordered by age ascending and then name ascending. Adult patients means age >= 18.
- List, adult, search, pagination, and sorted reads return 200 arrays. Search with a missing/blank name returns 400; no matches return 200 with an empty array. Invalid page values return 400.
- `GET /{id}` returns 200 with a `PatientDTO`, 400 for a nonpositive integer ID, and 404 when the record is missing. Create returns 201 with a `PatientDTO` and Location; update returns 200 with a `PatientDTO`; delete returns 204. Create/update return 400 for invalid DTOs or a nonexistent `doctorId`; update/delete return 404 for a missing record.

### Doctors

- `DoctorCreateDto` and `DoctorUpdateDto`: `{ name: string, specialty: string }`; both fields are required and 2–100 characters.
- `DoctorDTO` response: `{ id, name, specialty }`.
- `DoctorDetailDTO` response: `{ id, name, specialty, patients: [{ id, name, age }] }`.
- Search requires a nonblank `name` and uses the API's SQL `LIKE` contains pattern.
- Pagination accepts `pageNumber` >= 1 and `pageSize` 1–100. The response is a plain array with no total count.
- `GetAdultDoctors` means doctors linked to at least one patient age 18 or older; it does not describe the doctor's age. `with-patients` omits doctors without patients. `sorted` is name ascending.
- List, adult, search, relationship, pagination, and sorted reads return 200 arrays. Search with a missing/blank name returns 400; no matches return 200 with an empty array. Invalid page values return 400.
- `GET /{id}` returns 200 with a `DoctorDTO` or 404 when the record is missing (nonpositive integer IDs return 400). Create returns 201 with a `DoctorDTO` and Location; update returns 200 with a `DoctorDTO`; delete returns 204. Create/update return 400 for invalid DTOs; update/delete return 404 for missing records.

## Deliberate UI limits

- Dashboard counts are derived from actual endpoint data because there is no statistics endpoint. A “recent patients” claim is omitted because patient responses contain no creation timestamp.
- Pagination controls show the current page and use returned page length to determine whether another page may exist; the API does not return a total.
- There is no safe frontend feature for assigning the `Doctor` role. The UI does not expose a role selector or pretend that a registered patient can manage records.
- The frontend does not display or invent email, doctor contact details, patient creation dates, or fields absent from the API DTOs.
- Patient medical history is clinician-authored typed text, not structured diagnoses/allergies/operations; these entities do not exist in the original data model.
- Appointment reminders and realtime delivery are not implemented; notification records are available via the notification API.
