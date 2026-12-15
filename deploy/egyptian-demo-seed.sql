/*
  MediCore - Egyptian demo dataset for the Cairo hospital.
  Inserts 8 departments, 16 specialties, 8 doctors, 12 patients, 60 appointments (past, this week and future)
  and a short clinical record for each seeded patient.
  It only INSERTs: nothing is deleted or updated, and running it a second time adds nothing.
  Password for every seeded sign-in: MediCoreDemo#2026
  Sign-ins are dr.<first>.<last>@example.com and <first>.<last>@example.com; the script lists them at the end.
  Everything runs in one transaction: if any statement fails, nothing is applied.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @now datetime2 = SYSUTCDATETIME();
-- The hospital clock is Cairo. Egypt is UTC+2 in December; change to -180 if this is ever run during summer time.
DECLARE @cairoOffsetMinutes int = -120;
DECLARE @today date = CAST(DATEADD(minute, @cairoOffsetMinutes, @now) AS date);
-- .NET DayOfWeek of @today (Sunday = 0), computed without depending on DATEFIRST.
DECLARE @dow int = (((DATEDIFF(day, '19000101', @today) % 7) + 7) % 7 + 1) % 7;

CREATE TABLE #accounts (Email nvarchar(254), Role nvarchar(20), Hash nvarchar(max));
INSERT INTO #accounts VALUES
 (N'yasmine.abdelrahman@example.com',N'Doctor',N'AQAAAAIAAYagAAAAEFvRwoIgrxb/S13IoJsi85SSolKhIg5owHTC3sBtyjuN10D2mFt7Br0zcu8gu8W73w=='),
 (N'ahmed.elshazly@example.com',N'Doctor',N'AQAAAAIAAYagAAAAEMnBVzlWmd8DhYB1SYHLk1tCgpC8RgrIZyV8CUahI8lfQDNiocDZCFCkBHAvFtOByg=='),
 (N'khaled.mansour@example.com',N'Doctor',N'AQAAAAIAAYagAAAAECFkBU9qhY5Vc0mTsoclrT3UtTdvb2huecDhligbGKkVqP46RfMtr7Mr2/Oj8LIcGg=='),
 (N'heba.fouad@example.com',N'Doctor',N'AQAAAAIAAYagAAAAEI7siXnk6IBs1eHt5/erHE5FZrfjPtexrr/YT5sesvzqEsur2cQJw+0RjF1V/IZcrA=='),
 (N'tarek.selim@example.com',N'Doctor',N'AQAAAAIAAYagAAAAEH+D1CFMEeW07oICN+3Std+iSDLLgwWrG3OZke4qJyBs2CfY1YrKJtpyC5QBKMKH/g=='),
 (N'mona.kamel@example.com',N'Doctor',N'AQAAAAIAAYagAAAAEGFrPo6cJrIwrZu/bYTrLQm/i0sYzMLqzbZzp8KmnzVr+T/R8+m5tXvRRhT0uGO0HA=='),
 (N'sherif.nabil@example.com',N'Doctor',N'AQAAAAIAAYagAAAAECxEJI7dCPsweIOA0F7zFXpq72i8mvzGBPaUqUT+e6wup5MN0D5vibGf9hLqqIP5Qw=='),
 (N'rania.adel@example.com',N'Doctor',N'AQAAAAIAAYagAAAAEDafMvBdq/JUVzj9sIjKOFaXg7KJQ7WV1QIUqzjtER07rT5jipSTyGlaO0v6yP5Liw=='),
 (N'mostafa.ibrahim@example.com',N'Patient',N'AQAAAAIAAYagAAAAEJGsfVTzXK2NC26d75Hmcasw/vL2A4KLWmlJLw/ugXNgGSE9v98pmiO7Naro/kWXeg=='),
 (N'fatma.abdelaziz@example.com',N'Patient',N'AQAAAAIAAYagAAAAEHgoHDCRg1HaLXHR1yqb2X+5ATBdDCU94JlvC6UslTW861s2FyBDLyxXOgEn4S2AKQ=='),
 (N'mahmoud.gamal@example.com',N'Patient',N'AQAAAAIAAYagAAAAEAcdjuhY5I57izVrNpYYTRXIjlO9RVnr9V02Pz4flZA8yhGY9yCzdnGlybrUdH+/LA=='),
 (N'dalia.fathy@example.com',N'Patient',N'AQAAAAIAAYagAAAAEAx2GFbQj5kslXyiPJf2UhWvPiIbEgn55vvJOHCVuDRCa644bPUWkuDXy5o2mKpDhw=='),
 (N'hassan.elsayed@example.com',N'Patient',N'AQAAAAIAAYagAAAAEO2qSwTc93mV2mCd3LpEfTuY8DZRV1uW/nEhs5pUaFWzX7kgPEXH5odD6JegHF1HXw=='),
 (N'nada.farouk@example.com',N'Patient',N'AQAAAAIAAYagAAAAEBmr9TKiUESM0C27GHHhBxgEKf5xgm0G34niNFeGNWzgodLm7G7HIWciYHS09iXiqQ=='),
 (N'omar.sherif@example.com',N'Patient',N'AQAAAAIAAYagAAAAEDmuR5zUcuwKgK7016YLIoRSU2gnQ0cs4YA2dYggkexQW8Tf6n1c5cgzZd+s4iIPsQ=='),
 (N'salma.youssef@example.com',N'Patient',N'AQAAAAIAAYagAAAAEM1iaOW2hnh78/vuS/6UGSfB7EPqJ8zm9vlooG4vzX/FwInH7Sl3vF1eitzlUmIThw=='),
 (N'amr.naguib@example.com',N'Patient',N'AQAAAAIAAYagAAAAEOKDZ588yFcMwwqo9mhlzLASL36MDf4AJDITJo8lkEP4Ha8dNRV4WbWdsJrZLa8+LA=='),
 (N'yasmin.magdy@example.com',N'Patient',N'AQAAAAIAAYagAAAAEOrfu6sltZi62WsN3V1zzSaEQINBvP+H3nNGeFF3axwTZmaAtLcdXFhxcyF4KnSoOQ=='),
 (N'khaled.abouzeid@example.com',N'Patient',N'AQAAAAIAAYagAAAAEIx3RKew7IIrkwbUhMB7gMu8hknru88URdE3pwPG5U/njUijKUBBQtchcT+exNTn7A=='),
 (N'hoda.ramadan@example.com',N'Patient',N'AQAAAAIAAYagAAAAECrpXWOJPSY7F1HeGmhoVKWKHaDulN6/xsx3QbwGAGy66MfjVBNAsg31wmv6T5+pDw==');

CREATE TABLE #before (t sysname, n int);
INSERT INTO #before VALUES
 ('Departments',(SELECT COUNT(*) FROM Departments)),('Specialties',(SELECT COUNT(*) FROM Specialties)),
 ('Users',(SELECT COUNT(*) FROM Users)),('Doctors',(SELECT COUNT(*) FROM Doctors)),('Patients',(SELECT COUNT(*) FROM Patients)),
 ('DoctorAvailabilities',(SELECT COUNT(*) FROM DoctorAvailabilities)),('Appointments',(SELECT COUNT(*) FROM Appointments)),
 ('MedicalRecords',(SELECT COUNT(*) FROM MedicalRecords)),('PatientClinicalFacts',(SELECT COUNT(*) FROM PatientClinicalFacts)),
 ('PatientVitalSigns',(SELECT COUNT(*) FROM PatientVitalSigns)),('Prescriptions',(SELECT COUNT(*) FROM Prescriptions)),
 ('LabResults',(SELECT COUNT(*) FROM LabResults));

BEGIN TRANSACTION;

-- 1. Departments
INSERT INTO Departments (Name, NormalizedName, Description, Location, ContactNumber, IsActive, CreatedAtUtc)
SELECT v.Name, UPPER(v.Name), v.Descr, v.Loc, v.Contact, 1, @now FROM (VALUES
 (N'Cardiology',N'Interventional cardiology, heart failure and cardiac imaging for adults.',N'Building A · 2nd floor',N'+20 2 2365 4101'),
 (N'Pediatrics',N'Newborn care, child development and paediatric chest clinics.',N'Building B · 1st floor',N'+20 2 2365 4102'),
 (N'Orthopedics',N'Joint replacement, sports injuries and fracture clinics.',N'Building C · Ground floor',N'+20 2 2365 4103'),
 (N'Dermatology',N'Medical and cosmetic skin care, laser and phototherapy.',N'Building A · 1st floor',N'+20 2 2365 4104'),
 (N'Internal Medicine',N'Diabetes, endocrinology, digestive and general adult medicine.',N'Building B · 2nd floor',N'+20 2 2365 4105'),
 (N'General Surgery',N'Laparoscopic, colorectal and day-case surgery.',N'Building C · 1st floor',N'+20 2 2365 4106'),
 (N'Obstetrics & Gynecology',N'Antenatal care, high-risk pregnancy and fertility clinics.',N'Building D · 1st floor',N'+20 2 2365 4107'),
 (N'ENT',N'Ear, nose and throat clinics, audiology and sinus surgery.',N'Building D · Ground floor',N'+20 2 2365 4108')) v(Name, Descr, Loc, Contact)
WHERE NOT EXISTS (SELECT 1 FROM Departments x WHERE x.NormalizedName = UPPER(v.Name));

-- 2. Specialties, two per department
INSERT INTO Specialties (Name, NormalizedName, Description, DepartmentId, IsActive, CreatedAtUtc)
SELECT v.Name, UPPER(v.Name), N'Clinic in ' + v.Dept + N'.', d.Id, 1, @now FROM (VALUES
 (N'Interventional Cardiology',N'Cardiology'),
 (N'Cardiac Electrophysiology',N'Cardiology'),
 (N'Neonatology',N'Pediatrics'),
 (N'Pediatric Pulmonology',N'Pediatrics'),
 (N'Joint Replacement Surgery',N'Orthopedics'),
 (N'Sports Medicine & Arthroscopy',N'Orthopedics'),
 (N'Cosmetic Dermatology',N'Dermatology'),
 (N'Pediatric Dermatology',N'Dermatology'),
 (N'Endocrinology & Diabetes',N'Internal Medicine'),
 (N'Gastroenterology & Hepatology',N'Internal Medicine'),
 (N'Laparoscopic Surgery',N'General Surgery'),
 (N'Colorectal Surgery',N'General Surgery'),
 (N'Maternal-Fetal Medicine',N'Obstetrics & Gynecology'),
 (N'Reproductive Endocrinology & Infertility',N'Obstetrics & Gynecology'),
 (N'Rhinology & Sinus Surgery',N'ENT'),
 (N'Audiology & Otology',N'ENT')) v(Name, Dept)
JOIN Departments d ON d.NormalizedName = UPPER(v.Dept)
WHERE NOT EXISTS (SELECT 1 FROM Specialties x WHERE x.NormalizedName = UPPER(v.Name));

-- 3. Sign-in accounts
INSERT INTO Users (Username, Email, NormalizedEmail, EmailVerified, IsActive, CreatedAtUtc, HashedPassword, Role)
SELECT a.Email, a.Email, UPPER(a.Email), 1, 1, @now, a.Hash, a.Role FROM #accounts a
WHERE NOT EXISTS (SELECT 1 FROM Users x WHERE x.NormalizedEmail = UPPER(a.Email));

-- 4. Doctors
INSERT INTO Doctors (UserId, Name, Specialty, SpecialtyId, DepartmentId, DateOfBirth, Gender, PhoneNumber, Address,
 MedicalLicenseNumber, Qualifications, YearsOfExperience, ConsultationFee, Biography, EmploymentStatus, IsActive)
SELECT u.Id, v.Name, v.Spec, s.Id, d.Id, CONVERT(date, v.Dob, 23), v.Gender, v.Phone, v.Addr, v.Licence, v.Qual, v.Years, v.Fee, v.Bio, v.Employment, 1
FROM (VALUES
 (N'yasmine.abdelrahman@example.com',N'Dr. Yasmine Abdel-Rahman',N'Cardiology',N'Interventional Cardiology',N'Female','1979-04-18',N'+20 100 234 5678',N'12 El-Nasr Street, Nasr City, Cairo',N'EG-MOH-31845',N'MBBCh, MSc Cardiology (Cairo University), FESC',18,400,N'Interventional cardiologist working on coronary angiography and stent placement.',N'Full-time'),
 (N'ahmed.elshazly@example.com',N'Dr. Ahmed El-Shazly',N'Pediatrics',N'Neonatology',N'Male','1983-11-02',N'+20 111 345 6789',N'8 Makram Ebeid Street, Nasr City, Cairo',N'EG-MOH-40217',N'MBBCh, MD Pediatrics (Ain Shams University)',12,300,N'Neonatologist covering newborn care and follow-up of premature infants.',N'Full-time'),
 (N'khaled.mansour@example.com',N'Dr. Khaled Mansour',N'Orthopedics',N'Joint Replacement Surgery',N'Male','1971-06-25',N'+20 122 456 7890',N'45 Gameat El-Dowal El-Arabeya, Mohandessin, Giza',N'EG-MOH-27419',N'MBBCh, MSc Orthopedics, FRCS (Glasgow)',22,450,N'Joint replacement surgeon for hip and knee arthroplasty.',N'Full-time'),
 (N'heba.fouad@example.com',N'Dr. Heba Fouad',N'Dermatology',N'Cosmetic Dermatology',N'Female','1988-09-14',N'+20 128 567 8901',N'3 El-Hegaz Street, Heliopolis, Cairo',N'EG-MOH-45128',N'MBBCh, MSc Dermatology (Ain Shams University)',9,350,N'Dermatologist treating acne, pigmentation and laser cases.',N'Full-time'),
 (N'tarek.selim@example.com',N'Dr. Tarek Selim',N'Internal Medicine',N'Endocrinology & Diabetes',N'Male','1977-02-08',N'+20 100 678 9012',N'22 Syria Street, Mohandessin, Giza',N'EG-MOH-33920',N'MBBCh, MD Internal Medicine (Cairo University), MRCP (UK)',15,300,N'Internist running the diabetes and thyroid clinic.',N'Full-time'),
 (N'mona.kamel@example.com',N'Dr. Mona Kamel',N'General Surgery',N'Laparoscopic Surgery',N'Female','1975-12-30',N'+20 115 789 0123',N'17 El-Batal Ahmed Abdel-Aziz, Mohandessin, Giza',N'EG-MOH-29864',N'MBBCh, MSc General Surgery, MD (Cairo University)',17,500,N'Laparoscopic surgeon for gallbladder and hernia day-case procedures.',N'Full-time'),
 (N'sherif.nabil@example.com',N'Dr. Sherif Nabil',N'Obstetrics & Gynecology',N'Maternal-Fetal Medicine',N'Male','1973-07-19',N'+20 106 890 1234',N'60 Mosaddak Street, Dokki, Giza',N'EG-MOH-25671',N'MBBCh, MD Obstetrics & Gynecology (Ain Shams University)',20,450,N'High-risk pregnancy and antenatal ultrasound clinic.',N'Full-time'),
 (N'rania.adel@example.com',N'Dr. Rania Adel',N'ENT',N'Rhinology & Sinus Surgery',N'Female','1990-03-05',N'+20 120 901 2345',N'31 El-Thawra Street, Heliopolis, Cairo',N'EG-MOH-47802',N'MBBCh, MSc ENT (Alexandria University)',8,350,N'ENT surgeon with a sinus and allergy clinic.',N'Part-time')) v(Email, Name, Dept, Spec, Gender, Dob, Phone, Addr, Licence, Qual, Years, Fee, Bio, Employment)
JOIN Users u ON u.NormalizedEmail = UPPER(v.Email) AND u.Role = N'Doctor'
JOIN Departments d ON d.NormalizedName = UPPER(v.Dept)
JOIN Specialties s ON s.NormalizedName = UPPER(v.Spec)
WHERE NOT EXISTS (SELECT 1 FROM Doctors x WHERE x.UserId = u.Id);

-- 5. Clinic hours (Cairo time)
INSERT INTO DoctorAvailabilities (DoctorId, DayOfWeek, StartsAtUtc, EndsAtUtc)
SELECT dr.Id, v.Day, v.Starts, v.Ends FROM (VALUES
 (N'yasmine.abdelrahman@example.com',0,'09:00','17:00'),
 (N'yasmine.abdelrahman@example.com',1,'09:00','17:00'),
 (N'yasmine.abdelrahman@example.com',2,'09:00','17:00'),
 (N'yasmine.abdelrahman@example.com',3,'09:00','17:00'),
 (N'yasmine.abdelrahman@example.com',4,'09:00','17:00'),
 (N'ahmed.elshazly@example.com',0,'10:00','18:00'),
 (N'ahmed.elshazly@example.com',1,'10:00','18:00'),
 (N'ahmed.elshazly@example.com',2,'10:00','18:00'),
 (N'ahmed.elshazly@example.com',3,'10:00','18:00'),
 (N'ahmed.elshazly@example.com',4,'10:00','18:00'),
 (N'khaled.mansour@example.com',6,'09:00','15:00'),
 (N'khaled.mansour@example.com',0,'09:00','15:00'),
 (N'khaled.mansour@example.com',1,'09:00','15:00'),
 (N'khaled.mansour@example.com',2,'09:00','15:00'),
 (N'khaled.mansour@example.com',3,'09:00','15:00'),
 (N'heba.fouad@example.com',0,'12:00','20:00'),
 (N'heba.fouad@example.com',1,'12:00','20:00'),
 (N'heba.fouad@example.com',2,'12:00','20:00'),
 (N'heba.fouad@example.com',3,'12:00','20:00'),
 (N'heba.fouad@example.com',4,'12:00','20:00'),
 (N'tarek.selim@example.com',0,'09:00','16:00'),
 (N'tarek.selim@example.com',1,'09:00','16:00'),
 (N'tarek.selim@example.com',2,'09:00','16:00'),
 (N'tarek.selim@example.com',3,'09:00','16:00'),
 (N'tarek.selim@example.com',4,'09:00','16:00'),
 (N'mona.kamel@example.com',0,'08:00','14:00'),
 (N'mona.kamel@example.com',1,'08:00','14:00'),
 (N'mona.kamel@example.com',2,'08:00','14:00'),
 (N'mona.kamel@example.com',3,'08:00','14:00'),
 (N'mona.kamel@example.com',4,'08:00','14:00'),
 (N'sherif.nabil@example.com',6,'10:00','18:00'),
 (N'sherif.nabil@example.com',0,'10:00','18:00'),
 (N'sherif.nabil@example.com',1,'10:00','18:00'),
 (N'sherif.nabil@example.com',2,'10:00','18:00'),
 (N'sherif.nabil@example.com',3,'10:00','18:00'),
 (N'rania.adel@example.com',0,'11:00','19:00'),
 (N'rania.adel@example.com',2,'11:00','19:00'),
 (N'rania.adel@example.com',4,'11:00','19:00')) v(Email, Day, Starts, Ends)
JOIN Users u ON u.NormalizedEmail = UPPER(v.Email) AND u.Role = N'Doctor'
JOIN Doctors dr ON dr.UserId = u.Id
WHERE NOT EXISTS (SELECT 1 FROM DoctorAvailabilities x WHERE x.DoctorId = dr.Id AND x.DayOfWeek = v.Day);

-- 6. Patients
INSERT INTO Patients (UserId, DoctorId, Name, Age, DateOfBirth, Gender, Address, PhoneNumber, EmergencyContact, BloodType)
SELECT u.Id, dr.Id, v.Name,
  DATEDIFF(year, CONVERT(date, v.Dob, 23), @today) - CASE WHEN DATEADD(year, DATEDIFF(year, CONVERT(date, v.Dob, 23), @today), CONVERT(date, v.Dob, 23)) > @today THEN 1 ELSE 0 END,
  CONVERT(date, v.Dob, 23), v.Gender, v.Addr, v.Phone, v.Emergency, v.Blood
FROM (VALUES
 (N'mostafa.ibrahim@example.com',N'tarek.selim@example.com',N'Mostafa Ibrahim','1988-05-12',N'Male',N'14 El-Batal Ahmed Abdel-Aziz, Mohandessin, Giza',N'+20 100 112 3344',N'Fatma Ibrahim · +20 100 112 3345',N'A+'),
 (N'fatma.abdelaziz@example.com',N'tarek.selim@example.com',N'Fatma Abdel-Aziz','1975-01-23',N'Female',N'9 Abbas El-Akkad Street, Nasr City, Cairo',N'+20 111 223 4455',N'Hany Abdel-Aziz · +20 111 223 4456',N'O+'),
 (N'mahmoud.gamal@example.com',N'khaled.mansour@example.com',N'Mahmoud Gamal','1996-08-07',N'Male',N'5 Street 9, Maadi, Cairo',N'+20 122 334 5566',N'Sahar Gamal · +20 122 334 5567',N'B+'),
 (N'dalia.fathy@example.com',N'heba.fouad@example.com',N'Dalia Fathy','1992-03-19',N'Female',N'27 El-Mirghany Street, Heliopolis, Cairo',N'+20 128 445 6677',N'Nabil Fathy · +20 128 445 6678',N'AB+'),
 (N'hassan.elsayed@example.com',N'yasmine.abdelrahman@example.com',N'Hassan El-Sayed','1961-11-30',N'Male',N'18 Baghdad Street, Korba, Heliopolis, Cairo',N'+20 100 556 7788',N'Amal El-Sayed · +20 100 556 7789',N'A+'),
 (N'nada.farouk@example.com',N'heba.fouad@example.com',N'Nada Farouk','2001-06-15',N'Female',N'12 El-Teseen Street, New Cairo',N'+20 115 667 8899',N'Farouk Amin · +20 115 667 8900',N'O-'),
 (N'omar.sherif@example.com',N'ahmed.elshazly@example.com',N'Omar Sherif','2010-02-28',N'Male',N'7 El-Hay El-Asher, Sheikh Zayed, Giza',N'+20 101 778 9900',N'Maha Sherif · +20 101 778 9901',N'A+'),
 (N'salma.youssef@example.com',N'sherif.nabil@example.com',N'Salma Youssef','1984-09-09',N'Female',N'24 Brazil Street, Zamalek, Cairo',N'+20 106 889 0011',N'Tamer Youssef · +20 106 889 0012',N'B-'),
 (N'amr.naguib@example.com',N'mona.kamel@example.com',N'Amr Naguib','1979-04-02',N'Male',N'33 El-Choueifat Street, 6th of October City, Giza',N'+20 112 990 1122',N'Nevine Naguib · +20 112 990 1123',N'O+'),
 (N'yasmin.magdy@example.com',N'rania.adel@example.com',N'Yasmin Magdy','1994-12-21',N'Female',N'16 Shubra Street, Shubra El-Kheima, Qalyubia',N'+20 127 001 2233',N'Magdy Hanna · +20 127 001 2234',N'A-'),
 (N'khaled.abouzeid@example.com',N'yasmine.abdelrahman@example.com',N'Khaled Abou-Zeid','1957-07-11',N'Male',N'3 Abbassia Street, Abbassia, Cairo',N'+20 100 112 2255',N'Soad Abou-Zeid · +20 100 112 2256',N'AB-'),
 (N'hoda.ramadan@example.com',N'khaled.mansour@example.com',N'Hoda Ramadan','1968-10-27',N'Female',N'21 El-Haram Street, Haram, Giza',N'+20 109 223 3366',N'Sherine Ramadan · +20 109 223 3367',N'O+')) v(Email, PrimaryDoctor, Name, Dob, Gender, Addr, Phone, Emergency, Blood)
JOIN Users u ON u.NormalizedEmail = UPPER(v.Email) AND u.Role = N'Patient'
LEFT JOIN Users pu ON pu.NormalizedEmail = UPPER(v.PrimaryDoctor)
LEFT JOIN Doctors dr ON dr.UserId = pu.Id
WHERE NOT EXISTS (SELECT 1 FROM Patients x WHERE x.UserId = u.Id);

-- 7. Appointments: one per patient per week over five weeks, each on a day that doctor actually works.
CREATE TABLE #appt (DoctorEmail nvarchar(254), PatientEmail nvarchar(254), WeeksOffset int, Weekday int,
 ClinicMinute int, Status nvarchar(20), Reason nvarchar(1000), CancellationReason nvarchar(500), CreatedDaysAgo int, StartsAt datetime2);
INSERT INTO #appt (DoctorEmail, PatientEmail, WeeksOffset, Weekday, ClinicMinute, Status, Reason, CancellationReason, CreatedDaysAgo) VALUES
 (N'tarek.selim@example.com',N'mostafa.ibrahim@example.com',-2,0,540,N'Cancelled',N'Diabetes quarterly review',N'Patient could not attend.',16),
 (N'tarek.selim@example.com',N'mostafa.ibrahim@example.com',-1,1,630,N'Completed',N'Thyroid function follow-up',NULL,16),
 (N'yasmine.abdelrahman@example.com',N'mostafa.ibrahim@example.com',0,2,720,N'auto',N'Palpitations assessment',NULL,2),
 (N'khaled.mansour@example.com',N'mostafa.ibrahim@example.com',1,2,810,N'Pending',N'Osteoarthritis review',NULL,2),
 (N'tarek.selim@example.com',N'mostafa.ibrahim@example.com',2,4,900,N'Confirmed',N'Diabetes quarterly review',NULL,2),
 (N'tarek.selim@example.com',N'fatma.abdelaziz@example.com',-2,1,600,N'Completed',N'Thyroid function follow-up',NULL,16),
 (N'tarek.selim@example.com',N'fatma.abdelaziz@example.com',-1,2,690,N'Completed',N'Annual check-up',NULL,16),
 (N'yasmine.abdelrahman@example.com',N'fatma.abdelaziz@example.com',0,3,780,N'auto',N'Echocardiogram review',NULL,2),
 (N'yasmine.abdelrahman@example.com',N'fatma.abdelaziz@example.com',1,4,870,N'Confirmed',N'Chest pain evaluation',NULL,2),
 (N'tarek.selim@example.com',N'fatma.abdelaziz@example.com',2,0,540,N'Confirmed',N'Thyroid function follow-up',NULL,2),
 (N'khaled.mansour@example.com',N'mahmoud.gamal@example.com',-2,1,660,N'Completed',N'Lower back pain assessment',NULL,16),
 (N'khaled.mansour@example.com',N'mahmoud.gamal@example.com',-1,2,750,N'Completed',N'Osteoarthritis review',NULL,16),
 (N'mona.kamel@example.com',N'mahmoud.gamal@example.com',0,4,780,N'auto',N'Post-operative wound check',NULL,2),
 (N'mona.kamel@example.com',N'mahmoud.gamal@example.com',1,0,510,N'Confirmed',N'Gallstone consultation',NULL,2),
 (N'khaled.mansour@example.com',N'mahmoud.gamal@example.com',2,0,660,N'Cancelled',N'Lower back pain assessment',N'Patient could not attend.',2),
 (N'heba.fouad@example.com',N'dalia.fathy@example.com',-2,3,900,N'Completed',N'Hair loss consultation',NULL,16),
 (N'heba.fouad@example.com',N'dalia.fathy@example.com',-1,4,990,N'Completed',N'Acne treatment review',NULL,16),
 (N'rania.adel@example.com',N'dalia.fathy@example.com',0,4,1020,N'auto',N'Hearing assessment',NULL,2),
 (N'rania.adel@example.com',N'dalia.fathy@example.com',1,0,1110,N'Pending',N'Recurrent tonsillitis',NULL,2),
 (N'heba.fouad@example.com',N'dalia.fathy@example.com',2,2,780,N'Confirmed',N'Hair loss consultation',NULL,2),
 (N'yasmine.abdelrahman@example.com',N'hassan.elsayed@example.com',-2,4,780,N'Completed',N'Chest pain evaluation',NULL,16),
 (N'yasmine.abdelrahman@example.com',N'hassan.elsayed@example.com',-1,0,870,N'Completed',N'Follow-up for hypertension',NULL,16),
 (N'tarek.selim@example.com',N'hassan.elsayed@example.com',0,1,540,N'auto',N'Annual check-up',NULL,2),
 (N'khaled.mansour@example.com',N'hassan.elsayed@example.com',1,1,690,N'Confirmed',N'Osteoarthritis review',NULL,2),
 (N'yasmine.abdelrahman@example.com',N'hassan.elsayed@example.com',2,3,660,N'Confirmed',N'Chest pain evaluation',NULL,2),
 (N'heba.fouad@example.com',N'nada.farouk@example.com',-2,0,1020,N'Completed',N'Eczema follow-up',NULL,16),
 (N'heba.fouad@example.com',N'nada.farouk@example.com',-1,1,1110,N'Completed',N'Mole check',NULL,16),
 (N'rania.adel@example.com',N'nada.farouk@example.com',0,2,660,N'auto',N'Ear infection follow-up',NULL,2),
 (N'rania.adel@example.com',N'nada.farouk@example.com',1,4,750,N'Confirmed',N'Sinus pain and blocked nose',NULL,2),
 (N'heba.fouad@example.com',N'nada.farouk@example.com',2,4,900,N'Pending',N'Eczema follow-up',NULL,2),
 (N'ahmed.elshazly@example.com',N'omar.sherif@example.com',-2,1,960,N'Completed',N'Vaccination review',NULL,16),
 (N'ahmed.elshazly@example.com',N'omar.sherif@example.com',-1,2,1050,N'Completed',N'Recurrent abdominal pain',NULL,16),
 (N'heba.fouad@example.com',N'omar.sherif@example.com',0,3,780,N'auto',N'Acne treatment review',NULL,2),
 (N'rania.adel@example.com',N'omar.sherif@example.com',1,0,810,N'Pending',N'Hearing assessment',NULL,2),
 (N'ahmed.elshazly@example.com',N'omar.sherif@example.com',2,0,840,N'Confirmed',N'Vaccination review',NULL,2),
 (N'sherif.nabil@example.com',N'salma.youssef@example.com',-2,1,1020,N'Completed',N'Menstrual irregularity review',NULL,16),
 (N'sherif.nabil@example.com',N'salma.youssef@example.com',-1,2,630,N'Completed',N'Routine antenatal check',NULL,16),
 (N'tarek.selim@example.com',N'salma.youssef@example.com',0,4,720,N'auto',N'Thyroid function follow-up',NULL,2),
 (N'tarek.selim@example.com',N'salma.youssef@example.com',1,0,810,N'Confirmed',N'Annual check-up',NULL,2),
 (N'sherif.nabil@example.com',N'salma.youssef@example.com',2,0,900,N'Confirmed',N'Menstrual irregularity review',NULL,2),
 (N'mona.kamel@example.com',N'amr.naguib@example.com',-2,3,600,N'Completed',N'Post-operative wound check',NULL,16),
 (N'mona.kamel@example.com',N'amr.naguib@example.com',-1,4,690,N'Cancelled',N'Gallstone consultation',N'Patient could not attend.',16),
 (N'tarek.selim@example.com',N'amr.naguib@example.com',0,0,780,N'auto',N'Annual check-up',NULL,2),
 (N'tarek.selim@example.com',N'amr.naguib@example.com',1,1,870,N'Confirmed',N'Reflux and indigestion',NULL,2),
 (N'mona.kamel@example.com',N'amr.naguib@example.com',2,2,600,N'Pending',N'Post-operative wound check',NULL,2),
 (N'rania.adel@example.com',N'yasmin.magdy@example.com',-2,0,720,N'Cancelled',N'Hearing assessment',N'Patient could not attend.',16),
 (N'rania.adel@example.com',N'yasmin.magdy@example.com',-1,2,810,N'Completed',N'Recurrent tonsillitis',NULL,16),
 (N'heba.fouad@example.com',N'yasmin.magdy@example.com',0,1,960,N'auto',N'Hair loss consultation',NULL,2),
 (N'heba.fouad@example.com',N'yasmin.magdy@example.com',1,2,1050,N'Pending',N'Acne treatment review',NULL,2),
 (N'rania.adel@example.com',N'yasmin.magdy@example.com',2,2,1080,N'Confirmed',N'Hearing assessment',NULL,2),
 (N'yasmine.abdelrahman@example.com',N'khaled.abouzeid@example.com',-2,0,660,N'Completed',N'Palpitations assessment',NULL,16),
 (N'yasmine.abdelrahman@example.com',N'khaled.abouzeid@example.com',-1,1,750,N'Completed',N'Echocardiogram review',NULL,16),
 (N'tarek.selim@example.com',N'khaled.abouzeid@example.com',0,2,900,N'auto',N'Diabetes quarterly review',NULL,2),
 (N'khaled.mansour@example.com',N'khaled.abouzeid@example.com',1,2,690,N'Confirmed',N'Fracture follow-up',NULL,2),
 (N'yasmine.abdelrahman@example.com',N'khaled.abouzeid@example.com',2,4,540,N'Confirmed',N'Palpitations assessment',NULL,2),
 (N'khaled.mansour@example.com',N'hoda.ramadan@example.com',-2,0,840,N'Completed',N'Osteoarthritis review',NULL,16),
 (N'khaled.mansour@example.com',N'hoda.ramadan@example.com',-1,1,570,N'Completed',N'Knee pain assessment',NULL,16),
 (N'tarek.selim@example.com',N'hoda.ramadan@example.com',0,3,540,N'auto',N'Thyroid function follow-up',NULL,2),
 (N'tarek.selim@example.com',N'hoda.ramadan@example.com',1,4,630,N'Confirmed',N'Annual check-up',NULL,2),
 (N'khaled.mansour@example.com',N'hoda.ramadan@example.com',2,6,840,N'Pending',N'Osteoarthritis review',NULL,2);
UPDATE #appt SET StartsAt = DATEADD(minute, ClinicMinute + @cairoOffsetMinutes,
  CAST(DATEADD(day, Weekday - @dow + WeeksOffset * 7, @today) AS datetime2));
INSERT INTO Appointments (PatientId, DoctorId, StartsAt, Reason, Status, CreatedAt, CancellationReason)
SELECT p.Id, d.Id, a.StartsAt, a.Reason,
  CASE WHEN a.Status = N'auto' THEN CASE WHEN a.StartsAt <= @now THEN N'Completed' ELSE N'Confirmed' END ELSE a.Status END,
  DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -a.CreatedDaysAgo, @today) AS datetime2)), a.CancellationReason
FROM #appt a
JOIN Users pu ON pu.NormalizedEmail = UPPER(a.PatientEmail) AND pu.Role = N'Patient' JOIN Patients p ON p.UserId = pu.Id
JOIN Users du ON du.NormalizedEmail = UPPER(a.DoctorEmail) AND du.Role = N'Doctor' JOIN Doctors d ON d.UserId = du.Id
WHERE NOT EXISTS (SELECT 1 FROM Appointments x WHERE x.PatientId = p.Id AND x.StartsAt = a.StartsAt)
  AND NOT EXISTS (SELECT 1 FROM Appointments x WHERE x.DoctorId = d.Id AND x.StartsAt = a.StartsAt
                  AND x.Status NOT IN (N'Cancelled', N'Rejected', N'Completed'));

-- 8. Clinical records, one set per seeded patient (only where that patient has none yet).
-- 8a. Medical records
INSERT INTO MedicalRecords (PatientId, DoctorId, RecordType, Description, Diagnosis, ClinicalNotes, TreatmentPlan, FollowUpRecommendation, RecordedAt)
SELECT p.Id, d.Id, v.RecordType, v.Descr, v.Diag, v.Note, v.Treatment, v.FollowUp, DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -v.DaysAgo, @today) AS datetime2))
FROM (VALUES
 (N'mostafa.ibrahim@example.com',N'yasmine.abdelrahman@example.com',N'Visit',N'Quarterly diabetes review',N'Type 2 diabetes mellitus',N'HbA1c trending down on metformin; advised on diet and a 30 minute walk most days.',N'Continue metformin 500 mg twice daily; repeat HbA1c in three months.',N'Review in three months or sooner if home readings rise.',13),
 (N'fatma.abdelaziz@example.com',N'yasmine.abdelrahman@example.com',N'Visit',N'Hypertension follow-up',N'Essential hypertension',N'Home readings 135/85 on average. No headaches, no ankle swelling.',N'Continue amlodipine 5 mg once daily; reduce salt intake.',N'Review in eight weeks with a home reading log.',12),
 (N'mahmoud.gamal@example.com',N'mona.kamel@example.com',N'Visit',N'Knee injury assessment',N'Medial meniscus tear, right knee',N'Twisting injury while playing football. Tenderness over the medial joint line, stable ligaments.',N'Physiotherapy for six weeks; avoid pivoting sports.',N'Review if the knee locks or swells again.',11),
 (N'dalia.fathy@example.com',N'rania.adel@example.com',N'Visit',N'Acne review',N'Acne vulgaris, moderate',N'Inflammatory lesions on the cheeks improving on topical treatment.',N'Continue adapalene gel at night and a gentle cleanser.',N'Review in six weeks.',10),
 (N'hassan.elsayed@example.com',N'tarek.selim@example.com',N'Visit',N'Cardiology follow-up',N'Stable angina, hypertension',N'Chest tightness only on heavy exertion, no rest pain. ECG unchanged.',N'Continue bisoprolol and atorvastatin; carry glyceryl trinitrate spray.',N'Review in three months; stress test if symptoms change.',13),
 (N'nada.farouk@example.com',N'rania.adel@example.com',N'Visit',N'Eczema follow-up',N'Atopic dermatitis',N'Dry patches on the forearms and neck, milder than the last visit.',N'Emollients twice daily; hydrocortisone 1% for flare-ups only.',N'Review in two months.',12),
 (N'omar.sherif@example.com',N'heba.fouad@example.com',N'Visit',N'Sore throat assessment',N'Acute tonsillitis',N'Fever for three days with enlarged tonsils and no cough.',N'Amoxicillin for seven days, warm fluids and rest.',N'Return if the fever lasts past 48 hours.',11),
 (N'salma.youssef@example.com',N'tarek.selim@example.com',N'Visit',N'Antenatal check',N'Second trimester pregnancy, normal progress',N'Fetal heart heard, fundal height on dates, blood pressure normal.',N'Continue folic acid and iron; anomaly scan booked.',N'Next antenatal visit in four weeks.',10),
 (N'amr.naguib@example.com',N'tarek.selim@example.com',N'Visit',N'Gallstone consultation',N'Symptomatic cholelithiasis',N'Right upper quadrant pain after fatty meals; ultrasound confirms stones.',N'Listed for laparoscopic cholecystectomy; low fat diet meanwhile.',N'Pre-operative assessment in two weeks.',13),
 (N'yasmin.magdy@example.com',N'heba.fouad@example.com',N'Visit',N'Sinus assessment',N'Chronic rhinosinusitis',N'Nasal blockage and facial pressure for more than twelve weeks.',N'Saline irrigation twice daily and a nasal steroid spray.',N'Review in six weeks; CT sinuses if no improvement.',12),
 (N'khaled.abouzeid@example.com',N'tarek.selim@example.com',N'Visit',N'Arrhythmia review',N'Paroxysmal atrial fibrillation',N'Two short episodes since the last visit, both settled. On anticoagulation.',N'Continue apixaban; avoid caffeine in the evening.',N'Review in three months with a Holter.',11),
 (N'hoda.ramadan@example.com',N'tarek.selim@example.com',N'Visit',N'Knee osteoarthritis review',N'Bilateral knee osteoarthritis',N'Pain on stairs, worse on the left. No effusion.',N'Physiotherapy, weight management and paracetamol as needed.',N'Review in three months; consider imaging if pain increases.',10)) v(PatientEmail, DoctorEmail, RecordType, Descr, Diag, Note, Treatment, FollowUp, DaysAgo)
JOIN Users pu ON pu.NormalizedEmail = UPPER(v.PatientEmail) AND pu.Role = N'Patient' JOIN Patients p ON p.UserId = pu.Id
JOIN Users du ON du.NormalizedEmail = UPPER(v.DoctorEmail) AND du.Role = N'Doctor' JOIN Doctors d ON d.UserId = du.Id
WHERE NOT EXISTS (SELECT 1 FROM MedicalRecords x WHERE x.PatientId = p.Id);

-- 8b. Allergies and chronic conditions
INSERT INTO PatientClinicalFacts (PatientId, DoctorId, Kind, Name, Details, RecordedAtUtc)
SELECT p.Id, d.Id, v.Kind, v.Name, v.Details, DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -v.DaysAgo, @today) AS datetime2))
FROM (VALUES
 (N'mostafa.ibrahim@example.com',N'yasmine.abdelrahman@example.com',N'Allergy',N'Penicillin',N'Recorded at registration.',13),
 (N'mostafa.ibrahim@example.com',N'yasmine.abdelrahman@example.com',N'ChronicDisease',N'Hypertension',N'Ongoing follow-up in the clinic.',13),
 (N'fatma.abdelaziz@example.com',N'yasmine.abdelrahman@example.com',N'Allergy',N'No known drug allergies',N'Recorded at registration.',12),
 (N'fatma.abdelaziz@example.com',N'yasmine.abdelrahman@example.com',N'ChronicDisease',N'Type 2 diabetes mellitus',N'Ongoing follow-up in the clinic.',12),
 (N'mahmoud.gamal@example.com',N'mona.kamel@example.com',N'Allergy',N'NSAIDs',N'Recorded at registration.',11),
 (N'mahmoud.gamal@example.com',N'mona.kamel@example.com',N'ChronicDisease',N'Asthma',N'Ongoing follow-up in the clinic.',11),
 (N'dalia.fathy@example.com',N'rania.adel@example.com',N'Allergy',N'Dust mites',N'Recorded at registration.',10),
 (N'dalia.fathy@example.com',N'rania.adel@example.com',N'ChronicDisease',N'Allergic rhinitis',N'Ongoing follow-up in the clinic.',10),
 (N'hassan.elsayed@example.com',N'tarek.selim@example.com',N'Allergy',N'Penicillin',N'Recorded at registration.',13),
 (N'hassan.elsayed@example.com',N'tarek.selim@example.com',N'ChronicDisease',N'Ischaemic heart disease',N'Ongoing follow-up in the clinic.',13),
 (N'nada.farouk@example.com',N'rania.adel@example.com',N'Allergy',N'No known drug allergies',N'Recorded at registration.',12),
 (N'nada.farouk@example.com',N'rania.adel@example.com',N'ChronicDisease',N'Atopic dermatitis',N'Ongoing follow-up in the clinic.',12),
 (N'omar.sherif@example.com',N'heba.fouad@example.com',N'Allergy',N'No known drug allergies',N'Recorded at registration.',11),
 (N'omar.sherif@example.com',N'heba.fouad@example.com',N'ChronicDisease',N'None recorded',N'Ongoing follow-up in the clinic.',11),
 (N'salma.youssef@example.com',N'tarek.selim@example.com',N'Allergy',N'Latex',N'Recorded at registration.',10),
 (N'salma.youssef@example.com',N'tarek.selim@example.com',N'ChronicDisease',N'None recorded',N'Ongoing follow-up in the clinic.',10),
 (N'amr.naguib@example.com',N'tarek.selim@example.com',N'Allergy',N'No known drug allergies',N'Recorded at registration.',13),
 (N'amr.naguib@example.com',N'tarek.selim@example.com',N'ChronicDisease',N'None recorded',N'Ongoing follow-up in the clinic.',13),
 (N'yasmin.magdy@example.com',N'heba.fouad@example.com',N'Allergy',N'Dust mites',N'Recorded at registration.',12),
 (N'yasmin.magdy@example.com',N'heba.fouad@example.com',N'ChronicDisease',N'Chronic rhinosinusitis',N'Ongoing follow-up in the clinic.',12),
 (N'khaled.abouzeid@example.com',N'tarek.selim@example.com',N'Allergy',N'Sulfa drugs',N'Recorded at registration.',11),
 (N'khaled.abouzeid@example.com',N'tarek.selim@example.com',N'ChronicDisease',N'Atrial fibrillation',N'Ongoing follow-up in the clinic.',11),
 (N'hoda.ramadan@example.com',N'tarek.selim@example.com',N'Allergy',N'NSAIDs',N'Recorded at registration.',10),
 (N'hoda.ramadan@example.com',N'tarek.selim@example.com',N'ChronicDisease',N'Osteoarthritis',N'Ongoing follow-up in the clinic.',10)) v(PatientEmail, DoctorEmail, Kind, Name, Details, DaysAgo)
JOIN Users pu ON pu.NormalizedEmail = UPPER(v.PatientEmail) AND pu.Role = N'Patient' JOIN Patients p ON p.UserId = pu.Id
JOIN Users du ON du.NormalizedEmail = UPPER(v.DoctorEmail) AND du.Role = N'Doctor' JOIN Doctors d ON d.UserId = du.Id
WHERE NOT EXISTS (SELECT 1 FROM PatientClinicalFacts x WHERE x.PatientId = p.Id);

-- 8c. Vital signs
INSERT INTO PatientVitalSigns (PatientId, DoctorId, TemperatureCelsius, PulseBpm, SystolicMmHg, DiastolicMmHg, RespiratoryRate, WeightKg, HeightCm, OxygenSaturationPercent, RecordedAtUtc)
SELECT p.Id, d.Id, v.Temp, v.Pulse, v.Sys, v.Dia, v.Resp, v.Weight, v.Height, v.O2, DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -v.DaysAgo, @today) AS datetime2))
FROM (VALUES
 (N'mostafa.ibrahim@example.com',N'yasmine.abdelrahman@example.com',36.7,78,138,86,18,92.0,176.0,98,13),
 (N'fatma.abdelaziz@example.com',N'yasmine.abdelrahman@example.com',36.5,82,142,90,17,78.5,160.0,97,12),
 (N'mahmoud.gamal@example.com',N'mona.kamel@example.com',36.8,70,122,78,16,84.0,181.0,99,11),
 (N'dalia.fathy@example.com',N'rania.adel@example.com',36.6,74,118,76,16,61.0,165.0,99,10),
 (N'hassan.elsayed@example.com',N'tarek.selim@example.com',36.9,68,148,88,18,80.0,172.0,96,13),
 (N'nada.farouk@example.com',N'rania.adel@example.com',36.4,88,112,72,15,56.0,163.0,99,12),
 (N'omar.sherif@example.com',N'heba.fouad@example.com',37.4,102,108,66,20,42.5,158.0,97,11),
 (N'salma.youssef@example.com',N'tarek.selim@example.com',36.7,84,118,74,16,68.0,167.0,99,10),
 (N'amr.naguib@example.com',N'tarek.selim@example.com',36.8,76,128,82,17,88.0,179.0,98,13),
 (N'yasmin.magdy@example.com',N'heba.fouad@example.com',36.5,72,116,74,16,59.0,161.0,99,12),
 (N'khaled.abouzeid@example.com',N'tarek.selim@example.com',36.6,66,134,80,17,74.0,170.0,96,11),
 (N'hoda.ramadan@example.com',N'tarek.selim@example.com',36.7,80,146,88,18,86.0,168.0,98,10)) v(PatientEmail, DoctorEmail, Temp, Pulse, Sys, Dia, Resp, Weight, Height, O2, DaysAgo)
JOIN Users pu ON pu.NormalizedEmail = UPPER(v.PatientEmail) AND pu.Role = N'Patient' JOIN Patients p ON p.UserId = pu.Id
JOIN Users du ON du.NormalizedEmail = UPPER(v.DoctorEmail) AND du.Role = N'Doctor' JOIN Doctors d ON d.UserId = du.Id
WHERE NOT EXISTS (SELECT 1 FROM PatientVitalSigns x WHERE x.PatientId = p.Id);

-- 8d. Prescriptions
INSERT INTO Prescriptions (PatientId, DoctorId, Medication, Dosage, Frequency, Duration, PrescribedAt)
SELECT p.Id, d.Id, v.Med, v.Dose, v.Freq, v.Dur, DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -v.DaysAgo, @today) AS datetime2))
FROM (VALUES
 (N'mostafa.ibrahim@example.com',N'yasmine.abdelrahman@example.com',N'Metformin',N'500 mg',N'Twice daily after meals',N'90 days',13),
 (N'fatma.abdelaziz@example.com',N'yasmine.abdelrahman@example.com',N'Amlodipine',N'5 mg',N'Once daily',N'60 days',12),
 (N'dalia.fathy@example.com',N'rania.adel@example.com',N'Adapalene gel',N'0.1%',N'Once daily at night',N'45 days',10),
 (N'hassan.elsayed@example.com',N'tarek.selim@example.com',N'Atorvastatin',N'20 mg',N'Once daily at night',N'90 days',13),
 (N'nada.farouk@example.com',N'rania.adel@example.com',N'Cetirizine',N'10 mg',N'Once daily',N'30 days',12),
 (N'omar.sherif@example.com',N'heba.fouad@example.com',N'Amoxicillin',N'500 mg',N'Three times daily',N'7 days',11),
 (N'salma.youssef@example.com',N'tarek.selim@example.com',N'Ferrous sulfate',N'200 mg',N'Once daily',N'90 days',10),
 (N'amr.naguib@example.com',N'tarek.selim@example.com',N'Hyoscine butylbromide',N'10 mg',N'Three times daily as needed',N'14 days',13),
 (N'yasmin.magdy@example.com',N'heba.fouad@example.com',N'Mometasone nasal spray',N'50 mcg',N'Two sprays each nostril daily',N'60 days',12),
 (N'khaled.abouzeid@example.com',N'tarek.selim@example.com',N'Apixaban',N'5 mg',N'Twice daily',N'180 days',11),
 (N'hoda.ramadan@example.com',N'tarek.selim@example.com',N'Paracetamol',N'500 mg',N'Up to three times daily as needed',N'30 days',10)) v(PatientEmail, DoctorEmail, Med, Dose, Freq, Dur, DaysAgo)
JOIN Users pu ON pu.NormalizedEmail = UPPER(v.PatientEmail) AND pu.Role = N'Patient' JOIN Patients p ON p.UserId = pu.Id
JOIN Users du ON du.NormalizedEmail = UPPER(v.DoctorEmail) AND du.Role = N'Doctor' JOIN Doctors d ON d.UserId = du.Id
WHERE NOT EXISTS (SELECT 1 FROM Prescriptions x WHERE x.PatientId = p.Id);

-- 8e. Laboratory results
INSERT INTO LabResults (PatientId, DoctorId, TestName, ResultSummary, Status, ResultDate)
SELECT p.Id, d.Id, v.Test, v.Summary, v.Status, DATEADD(minute, 600 + @cairoOffsetMinutes, CAST(DATEADD(day, -v.DaysAgo, @today) AS datetime2))
FROM (VALUES
 (N'mostafa.ibrahim@example.com',N'yasmine.abdelrahman@example.com',N'HbA1c',N'7.1 percent, above target',N'Available',13),
 (N'fatma.abdelaziz@example.com',N'yasmine.abdelrahman@example.com',N'Lipid profile',N'LDL 2.4 mmol/L, within target',N'Available',12),
 (N'dalia.fathy@example.com',N'rania.adel@example.com',N'Vitamin D',N'18 ng/mL, low',N'Abnormal',10),
 (N'hassan.elsayed@example.com',N'tarek.selim@example.com',N'Troponin',N'Negative',N'Available',13),
 (N'nada.farouk@example.com',N'rania.adel@example.com',N'Complete blood count',N'Within normal limits',N'Available',12),
 (N'omar.sherif@example.com',N'heba.fouad@example.com',N'Throat swab',N'Group A streptococcus positive',N'Abnormal',11),
 (N'salma.youssef@example.com',N'tarek.selim@example.com',N'Blood group and antibody screen',N'O positive, no antibodies',N'Available',10),
 (N'amr.naguib@example.com',N'tarek.selim@example.com',N'Abdominal ultrasound',N'Multiple gallstones, no duct dilatation',N'Abnormal',13),
 (N'yasmin.magdy@example.com',N'heba.fouad@example.com',N'CT sinuses',N'Mucosal thickening, maxillary sinuses',N'Available',12),
 (N'khaled.abouzeid@example.com',N'tarek.selim@example.com',N'TSH',N'2.1 mIU/L, normal',N'Available',11),
 (N'hoda.ramadan@example.com',N'tarek.selim@example.com',N'X-ray both knees',N'Medial compartment narrowing, left worse',N'Available',10)) v(PatientEmail, DoctorEmail, Test, Summary, Status, DaysAgo)
JOIN Users pu ON pu.NormalizedEmail = UPPER(v.PatientEmail) AND pu.Role = N'Patient' JOIN Patients p ON p.UserId = pu.Id
JOIN Users du ON du.NormalizedEmail = UPPER(v.DoctorEmail) AND du.Role = N'Doctor' JOIN Doctors d ON d.UserId = du.Id
WHERE NOT EXISTS (SELECT 1 FROM LabResults x WHERE x.PatientId = p.Id);

-- 9. Audit trail entry, attributed to the admin account that already exists.
INSERT INTO AdminAuditLogs (ActorUserId, ActorRole, Action, EntityType, EntityId, OccurredAtUtc, SafeMetadataJson)
SELECT (SELECT TOP 1 Id FROM Users WHERE Role = N'Admin' ORDER BY Id), N'Admin', N'DemoDataSeeded', N'DemoDataset',
  N'medicore-egyptian-demo-v1', @now, N'{"synthetic":true,"departments":8,"specialties":16,"doctors":8,"patients":12,"appointments":60}'
WHERE EXISTS (SELECT 1 FROM Users WHERE Role = N'Admin')
  AND NOT EXISTS (SELECT 1 FROM AdminAuditLogs WHERE Action = N'DemoDataSeeded' AND EntityId = N'medicore-egyptian-demo-v1');

COMMIT TRANSACTION;

-- What changed, and the accounts that were seeded.
CREATE TABLE #after (t sysname, n int);
INSERT INTO #after VALUES
 ('Departments',(SELECT COUNT(*) FROM Departments)),('Specialties',(SELECT COUNT(*) FROM Specialties)),
 ('Users',(SELECT COUNT(*) FROM Users)),('Doctors',(SELECT COUNT(*) FROM Doctors)),('Patients',(SELECT COUNT(*) FROM Patients)),
 ('DoctorAvailabilities',(SELECT COUNT(*) FROM DoctorAvailabilities)),('Appointments',(SELECT COUNT(*) FROM Appointments)),
 ('MedicalRecords',(SELECT COUNT(*) FROM MedicalRecords)),('PatientClinicalFacts',(SELECT COUNT(*) FROM PatientClinicalFacts)),
 ('PatientVitalSigns',(SELECT COUNT(*) FROM PatientVitalSigns)),('Prescriptions',(SELECT COUNT(*) FROM Prescriptions)),
 ('LabResults',(SELECT COUNT(*) FROM LabResults));
SELECT b.t AS [Table], b.n AS [Before], a.n AS [After], a.n - b.n AS [Added] FROM #before b JOIN #after a ON a.t = b.t;
SELECT Role, Email FROM #accounts ORDER BY Role DESC, Email;
SELECT Status, COUNT(*) AS Appointments FROM Appointments WHERE StartsAt >= DATEADD(day,-14,@today) GROUP BY Status ORDER BY Status;
