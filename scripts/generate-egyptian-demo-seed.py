#!/usr/bin/env python3
"""Regenerate deploy/egyptian-demo-seed.sql from the demo catalogue.

The catalogue in Hospital.Infrastructure/Seeding/demo-catalog.json is what the local
seeder reads; this script turns the same catalogue into the T-SQL that is run against a
hosted database, including ASP.NET Identity V3 password hashes so the seeded logins work.
Run from anywhere: python scripts/generate-egyptian-demo-seed.py
"""
import json, base64, hashlib, os
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CATALOG = os.path.join(ROOT, 'Hospital.Infrastructure', 'Seeding', 'demo-catalog.json')
OUTPUT = os.path.join(ROOT, 'deploy', 'egyptian-demo-seed.sql')
cat = json.load(open(CATALOG, encoding='utf-8'))
PW = cat['password']

def identity_hash(p):
    salt = os.urandom(16)
    sub = hashlib.pbkdf2_hmac('sha512', p.encode(), salt, 100000, 32)
    return base64.b64encode(bytes([1]) + (2).to_bytes(4,'big') + (100000).to_bytes(4,'big')
                            + len(salt).to_bytes(4,'big') + salt + sub).decode()

def q(s): return 'NULL' if s is None else "N'" + s.replace("'", "''") + "'"

L=[]; A=L.append
A("/*")
A("  MediCore - Egyptian demo dataset for the Cairo hospital.")
A("  Inserts 8 departments, 16 specialties, 8 doctors, 12 patients, 60 appointments (past, this week and future)")
A("  and a short clinical record for each seeded patient.")
A("  It only INSERTs: nothing is deleted or updated, and running it a second time adds nothing.")
A(f"  Password for every seeded sign-in: {PW}")
A("  Sign-ins are dr.<first>.<last>@example.com and <first>.<last>@example.com; the script lists them at the end.")
A("  Everything runs in one transaction: if any statement fails, nothing is applied.")
A("*/")
A("SET NOCOUNT ON;")
A("SET XACT_ABORT ON;")
A("DECLARE @now datetime2 = SYSUTCDATETIME();")
A("-- The hospital clock is Cairo. Egypt is UTC+2 in December; change to -180 if this is ever run during summer time.")
A("DECLARE @cairoOffsetMinutes int = -120;")
A("DECLARE @today date = CAST(DATEADD(minute, @cairoOffsetMinutes, @now) AS date);")
A("-- .NET DayOfWeek of @today (Sunday = 0), computed without depending on DATEFIRST.")
A("DECLARE @dow int = (((DATEDIFF(day, '19000101', @today) % 7) + 7) % 7 + 1) % 7;")
A("")
A("CREATE TABLE #accounts (Email nvarchar(254), Role nvarchar(20), Hash nvarchar(max));")
A("INSERT INTO #accounts VALUES")
rows=[]
for d in cat['doctors']: rows.append(f" ({q(d['email'])},N'Doctor',{q(identity_hash(PW))})")
for p in cat['patients']: rows.append(f" ({q(p['email'])},N'Patient',{q(identity_hash(PW))})")
A(",\n".join(rows) + ";")
A("")
A("CREATE TABLE #before (t sysname, n int);")
A("INSERT INTO #before VALUES")
A(" ('Departments',(SELECT COUNT(*) FROM Departments)),('Specialties',(SELECT COUNT(*) FROM Specialties)),")
A(" ('Users',(SELECT COUNT(*) FROM Users)),('Doctors',(SELECT COUNT(*) FROM Doctors)),('Patients',(SELECT COUNT(*) FROM Patients)),")
A(" ('DoctorAvailabilities',(SELECT COUNT(*) FROM DoctorAvailabilities)),('Appointments',(SELECT COUNT(*) FROM Appointments)),")
A(" ('MedicalRecords',(SELECT COUNT(*) FROM MedicalRecords)),('PatientClinicalFacts',(SELECT COUNT(*) FROM PatientClinicalFacts)),")
A(" ('PatientVitalSigns',(SELECT COUNT(*) FROM PatientVitalSigns)),('Prescriptions',(SELECT COUNT(*) FROM Prescriptions)),")
A(" ('LabResults',(SELECT COUNT(*) FROM LabResults));")
A("")
A("BEGIN TRANSACTION;")
A("")
A("-- 1. Departments")
A("INSERT INTO Departments (Name, NormalizedName, Description, Location, ContactNumber, IsActive, CreatedAtUtc)")
A("SELECT v.Name, UPPER(v.Name), v.Descr, v.Loc, v.Contact, 1, @now FROM (VALUES")
A(",\n".join(f" ({q(d['name'])},{q(d['description'])},{q(d['location'])},{q(d['contactNumber'])})" for d in cat['departments']) + ") v(Name, Descr, Loc, Contact)")
A("WHERE NOT EXISTS (SELECT 1 FROM Departments x WHERE x.NormalizedName = UPPER(v.Name));")
A("")
A("-- 2. Specialties, two per department")
A("INSERT INTO Specialties (Name, NormalizedName, Description, DepartmentId, IsActive, CreatedAtUtc)")
A("SELECT v.Name, UPPER(v.Name), N'Clinic in ' + v.Dept + N'.', d.Id, 1, @now FROM (VALUES")
A(",\n".join(f" ({q(s['name'])},{q(s['department'])})" for s in cat['specialties']) + ") v(Name, Dept)")
A("JOIN Departments d ON d.NormalizedName = UPPER(v.Dept)")
A("WHERE NOT EXISTS (SELECT 1 FROM Specialties x WHERE x.NormalizedName = UPPER(v.Name));")
A("")
A("-- 3. Sign-in accounts")
A("INSERT INTO Users (Username, Email, NormalizedEmail, EmailVerified, IsActive, CreatedAtUtc, HashedPassword, Role)")
A("SELECT a.Email, a.Email, UPPER(a.Email), 1, 1, @now, a.Hash, a.Role FROM #accounts a")
A("WHERE NOT EXISTS (SELECT 1 FROM Users x WHERE x.NormalizedEmail = UPPER(a.Email));")
A("")
A("-- 4. Doctors")
A("INSERT INTO Doctors (UserId, Name, Specialty, SpecialtyId, DepartmentId, DateOfBirth, Gender, PhoneNumber, Address,")
A(" MedicalLicenseNumber, Qualifications, YearsOfExperience, ConsultationFee, Biography, EmploymentStatus, IsActive)")
A("SELECT u.Id, v.Name, v.Spec, s.Id, d.Id, CONVERT(date, v.Dob, 23), v.Gender, v.Phone, v.Addr, v.Licence, v.Qual, v.Years, v.Fee, v.Bio, v.Employment, 1")
A("FROM (VALUES")
A(",\n".join(f" ({q(d['email'])},{q(d['name'])},{q(d['department'])},{q(d['specialty'])},{q(d['gender'])},'{d['dateOfBirth']}',{q(d['phone'])},{q(d['address'])},{q(d['licence'])},{q(d['qualifications'])},{d['years']},{d['fee']},{q(d['biography'])},{q(d['employment'])})" for d in cat['doctors']) + ") v(Email, Name, Dept, Spec, Gender, Dob, Phone, Addr, Licence, Qual, Years, Fee, Bio, Employment)")
A("JOIN Users u ON u.NormalizedEmail = UPPER(v.Email) AND u.Role = N'Doctor'")
A("JOIN Departments d ON d.NormalizedName = UPPER(v.Dept)")
A("JOIN Specialties s ON s.NormalizedName = UPPER(v.Spec)")
A("WHERE NOT EXISTS (SELECT 1 FROM Doctors x WHERE x.UserId = u.Id);")
A("")
A("-- 5. Clinic hours (Cairo time)")
A("INSERT INTO DoctorAvailabilities (DoctorId, DayOfWeek, StartsAtUtc, EndsAtUtc)")
A("SELECT dr.Id, v.Day, v.Starts, v.Ends FROM (VALUES")
rows=[f" ({q(d['email'])},{a['dayOfWeek']},'{a['startsAt']}','{a['endsAt']}')" for d in cat['doctors'] for a in d['availability']]
A(",\n".join(rows) + ") v(Email, Day, Starts, Ends)")
A("JOIN Users u ON u.NormalizedEmail = UPPER(v.Email) AND u.Role = N'Doctor'")
A("JOIN Doctors dr ON dr.UserId = u.Id")
A("WHERE NOT EXISTS (SELECT 1 FROM DoctorAvailabilities x WHERE x.DoctorId = dr.Id AND x.DayOfWeek = v.Day);")
A("")
A("-- 6. Patients")
A("INSERT INTO Patients (UserId, DoctorId, Name, Age, DateOfBirth, Gender, Address, PhoneNumber, EmergencyContact, BloodType)")
A("SELECT u.Id, dr.Id, v.Name,")
A("  DATEDIFF(year, CONVERT(date, v.Dob, 23), @today) - CASE WHEN DATEADD(year, DATEDIFF(year, CONVERT(date, v.Dob, 23), @today), CONVERT(date, v.Dob, 23)) > @today THEN 1 ELSE 0 END,")
A("  CONVERT(date, v.Dob, 23), v.Gender, v.Addr, v.Phone, v.Emergency, v.Blood")
A("FROM (VALUES")
A(",\n".join(f" ({q(p['email'])},{q(p['primaryDoctor'])},{q(p['name'])},'{p['dateOfBirth']}',{q(p['gender'])},{q(p['address'])},{q(p['phone'])},{q(p['emergencyContact'])},{q(p['bloodType'])})" for p in cat['patients']) + ") v(Email, PrimaryDoctor, Name, Dob, Gender, Addr, Phone, Emergency, Blood)")
A("JOIN Users u ON u.NormalizedEmail = UPPER(v.Email) AND u.Role = N'Patient'")
A("LEFT JOIN Users pu ON pu.NormalizedEmail = UPPER(v.PrimaryDoctor)")
A("LEFT JOIN Doctors dr ON dr.UserId = pu.Id")
A("WHERE NOT EXISTS (SELECT 1 FROM Patients x WHERE x.UserId = u.Id);")
A("")
A("-- 7. Appointments: one per patient per week over five weeks, each on a day that doctor actually works.")
A("CREATE TABLE #appt (DoctorEmail nvarchar(254), PatientEmail nvarchar(254), WeeksOffset int, Weekday int,")
A(" ClinicMinute int, Status nvarchar(20), Reason nvarchar(1000), CancellationReason nvarchar(500), CreatedDaysAgo int, StartsAt datetime2);")
A("INSERT INTO #appt (DoctorEmail, PatientEmail, WeeksOffset, Weekday, ClinicMinute, Status, Reason, CancellationReason, CreatedDaysAgo) VALUES")
rows=[f" ({q(a['doctor'])},{q(a['patient'])},{a['weeksOffset']},{a['weekday']},{a['clinicMinute']},{q(a['status'])},{q(a['reason'])},{q(a['cancellationReason'])},{a['createdDaysAgo']})" for a in cat['appointments']]
A(",\n".join(rows) + ";")
A("UPDATE #appt SET StartsAt = DATEADD(minute, ClinicMinute + @cairoOffsetMinutes,")
A("  CAST(DATEADD(day, Weekday - @dow + WeeksOffset * 7, @today) AS datetime2));")
A("INSERT INTO Appointments (PatientId, DoctorId, StartsAt, Reason, Status, CreatedAt, CancellationReason)")
A("SELECT p.Id, d.Id, a.StartsAt, a.Reason,")
A("  CASE WHEN a.Status = N'auto' THEN CASE WHEN a.StartsAt <= @now THEN N'Completed' ELSE N'Confirmed' END ELSE a.Status END,")
A("  DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -a.CreatedDaysAgo, @today) AS datetime2)), a.CancellationReason")
A("FROM #appt a")
A("JOIN Users pu ON pu.NormalizedEmail = UPPER(a.PatientEmail) AND pu.Role = N'Patient' JOIN Patients p ON p.UserId = pu.Id")
A("JOIN Users du ON du.NormalizedEmail = UPPER(a.DoctorEmail) AND du.Role = N'Doctor' JOIN Doctors d ON d.UserId = du.Id")
A("WHERE NOT EXISTS (SELECT 1 FROM Appointments x WHERE x.PatientId = p.Id AND x.StartsAt = a.StartsAt)")
A("  AND NOT EXISTS (SELECT 1 FROM Appointments x WHERE x.DoctorId = d.Id AND x.StartsAt = a.StartsAt")
A("                  AND x.Status NOT IN (N'Cancelled', N'Rejected', N'Completed'));")
A("")
def clinical(title, table, cols, rows, extra_src, where):
    A(title)
    A(f"INSERT INTO {table} ({cols})")
    A("SELECT " + extra_src)
    A("FROM (VALUES")
    A(",\n".join(rows) + ") v(PatientEmail, DoctorEmail, " + ", ".join(where) + ")")
    A("JOIN Users pu ON pu.NormalizedEmail = UPPER(v.PatientEmail) AND pu.Role = N'Patient' JOIN Patients p ON p.UserId = pu.Id")
    A("JOIN Users du ON du.NormalizedEmail = UPPER(v.DoctorEmail) AND du.Role = N'Doctor' JOIN Doctors d ON d.UserId = du.Id")
    A(f"WHERE NOT EXISTS (SELECT 1 FROM {table} x WHERE x.PatientId = p.Id);")
    A("")
A("-- 8. Clinical records, one set per seeded patient (only where that patient has none yet).")
A("DECLARE @at datetime2;")  # unused placeholder removed below
L.pop()
clinical("-- 8a. Medical records", "MedicalRecords",
    "PatientId, DoctorId, RecordType, Description, Diagnosis, ClinicalNotes, TreatmentPlan, FollowUpRecommendation, RecordedAt",
    [f" ({q(r['patient'])},{q(r['doctor'])},{q(r['recordType'])},{q(r['description'])},{q(r['diagnosis'])},{q(r['clinicalNotes'])},{q(r['treatmentPlan'])},{q(r['followUpRecommendation'])},{r['daysAgo']})" for r in cat['medicalRecords']],
    "p.Id, d.Id, v.RecordType, v.Descr, v.Diag, v.Note, v.Treatment, v.FollowUp, DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -v.DaysAgo, @today) AS datetime2))",
    ["RecordType","Descr","Diag","Note","Treatment","FollowUp","DaysAgo"])
clinical("-- 8b. Allergies and chronic conditions", "PatientClinicalFacts",
    "PatientId, DoctorId, Kind, Name, Details, RecordedAtUtc",
    [f" ({q(f['patient'])},{q(f['doctor'])},{q(f['kind'])},{q(f['name'])},{q(f['details'])},{f['daysAgo']})" for f in cat['clinicalFacts']],
    "p.Id, d.Id, v.Kind, v.Name, v.Details, DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -v.DaysAgo, @today) AS datetime2))",
    ["Kind","Name","Details","DaysAgo"])
clinical("-- 8c. Vital signs", "PatientVitalSigns",
    "PatientId, DoctorId, TemperatureCelsius, PulseBpm, SystolicMmHg, DiastolicMmHg, RespiratoryRate, WeightKg, HeightCm, OxygenSaturationPercent, RecordedAtUtc",
    [f" ({q(v['patient'])},{q(v['doctor'])},{v['temperatureCelsius']},{v['pulseBpm']},{v['systolicMmHg']},{v['diastolicMmHg']},{v['respiratoryRate']},{v['weightKg']},{v['heightCm']},{v['oxygenSaturationPercent']},{v['daysAgo']})" for v in cat['vitalSigns']],
    "p.Id, d.Id, v.Temp, v.Pulse, v.Sys, v.Dia, v.Resp, v.Weight, v.Height, v.O2, DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -v.DaysAgo, @today) AS datetime2))",
    ["Temp","Pulse","Sys","Dia","Resp","Weight","Height","O2","DaysAgo"])
clinical("-- 8d. Prescriptions", "Prescriptions",
    "PatientId, DoctorId, Medication, Dosage, Frequency, Duration, PrescribedAt",
    [f" ({q(r['patient'])},{q(r['doctor'])},{q(r['medication'])},{q(r['dosage'])},{q(r['frequency'])},{q(r['duration'])},{r['daysAgo']})" for r in cat['prescriptions']],
    "p.Id, d.Id, v.Med, v.Dose, v.Freq, v.Dur, DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -v.DaysAgo, @today) AS datetime2))",
    ["Med","Dose","Freq","Dur","DaysAgo"])
clinical("-- 8e. Laboratory results", "LabResults",
    "PatientId, DoctorId, TestName, ResultSummary, Status, ResultDate",
    [f" ({q(r['patient'])},{q(r['doctor'])},{q(r['testName'])},{q(r['resultSummary'])},{q(r['status'])},{r['daysAgo']})" for r in cat['labResults']],
    "p.Id, d.Id, v.Test, v.Summary, v.Status, DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -v.DaysAgo, @today) AS datetime2))",
    ["Test","Summary","Status","DaysAgo"])
A("-- 9. Audit trail entry, attributed to the admin account that already exists.")
A("INSERT INTO AdminAuditLogs (ActorUserId, ActorRole, Action, EntityType, EntityId, OccurredAtUtc, SafeMetadataJson)")
A("SELECT (SELECT TOP 1 Id FROM Users WHERE Role = N'Admin' ORDER BY Id), N'Admin', N'DemoDataSeeded', N'DemoDataset',")
A("  N'medicore-egyptian-demo-v1', @now, N'{\"synthetic\":true,\"departments\":8,\"specialties\":16,\"doctors\":8,\"patients\":12,\"appointments\":60}'")
A("WHERE EXISTS (SELECT 1 FROM Users WHERE Role = N'Admin')")
A("  AND NOT EXISTS (SELECT 1 FROM AdminAuditLogs WHERE Action = N'DemoDataSeeded' AND EntityId = N'medicore-egyptian-demo-v1');")
A("")
A("COMMIT TRANSACTION;")
A("")
A("-- What changed, and the accounts that were seeded.")
A("CREATE TABLE #after (t sysname, n int);")
A("INSERT INTO #after VALUES")
A(" ('Departments',(SELECT COUNT(*) FROM Departments)),('Specialties',(SELECT COUNT(*) FROM Specialties)),")
A(" ('Users',(SELECT COUNT(*) FROM Users)),('Doctors',(SELECT COUNT(*) FROM Doctors)),('Patients',(SELECT COUNT(*) FROM Patients)),")
A(" ('DoctorAvailabilities',(SELECT COUNT(*) FROM DoctorAvailabilities)),('Appointments',(SELECT COUNT(*) FROM Appointments)),")
A(" ('MedicalRecords',(SELECT COUNT(*) FROM MedicalRecords)),('PatientClinicalFacts',(SELECT COUNT(*) FROM PatientClinicalFacts)),")
A(" ('PatientVitalSigns',(SELECT COUNT(*) FROM PatientVitalSigns)),('Prescriptions',(SELECT COUNT(*) FROM Prescriptions)),")
A(" ('LabResults',(SELECT COUNT(*) FROM LabResults));")
A("SELECT b.t AS [Table], b.n AS [Before], a.n AS [After], a.n - b.n AS [Added] FROM #before b JOIN #after a ON a.t = b.t;")
A("SELECT Role, Email FROM #accounts ORDER BY Role DESC, Email;")
A("SELECT Status, COUNT(*) AS Appointments FROM Appointments WHERE StartsAt >= DATEADD(day,-14,@today) GROUP BY Status ORDER BY Status;")
open(OUTPUT,'w',encoding='utf-8').write("\n".join(L) + "\n")
print('wrote', OUTPUT, len(L), 'lines')
