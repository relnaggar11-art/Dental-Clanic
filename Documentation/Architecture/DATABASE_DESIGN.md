# Database Design — Dental Clinic Management System (DCMS)

> **DBMS:** Microsoft SQL Server (EF Core Code-First Migrations)  
> **Primary Key Strategy:** `uniqueidentifier` (sequential GUIDs / `Guid.CreateVersion7()` in .NET 9/10) for business & transactional tables; natural/standard codes (`FdiCode int`, `SurfaceCode varchar(2)`) for static ISO 3950 dental catalogs.  
> **Time Strategy:** Store all timestamps in UTC (`datetime2(3)`). Store recurring weekly schedule windows as SQL `time(0)`.

---

## 1. Entity Inventory (Prompt Core + Research Refinements)

| Category | Entities |
| :--- | :--- |
| **Identity & Security** | `ApplicationUser`, `ApplicationRole`, `RefreshToken`, `AuditLog` |
| **Clinic & Staff** | `ClinicSettings`, `Doctor`, `Employee`, `DoctorSchedule`, `DoctorTimeOff` |
| **Patients & Files** | `Patient`, `PatientAttachment` |
| **Scheduling** | `Appointment` |
| **Clinical & Odontogram** | `MedicalRecord`, `MedicalRecordAddendum`, `Diagnosis`, `ToothCatalog`, `SurfaceCatalog`, `PatientToothStatus`, `ToothCondition` |
| **Treatments & Rx** | `Procedure`, `TreatmentPlan`, `TreatmentItem`, `Prescription`, `PrescriptionItem` |
| **Billing & Payments** | `Invoice`, `InvoiceItem`, `Payment` |
| **Inventory (V2 Added)** | `InventoryItem`, `InventoryTransaction` |

---

## 2. Data Dictionary (Key Tables, Types & Constraints)

### 2.1 Identity & Staff Tables
1. **`ApplicationUser`** (extends `IdentityUser<Guid>`)
   - `FullName nvarchar(150) NOT NULL`
   - `IsActive bit NOT NULL DEFAULT 1`
   - `CreatedAtUtc datetime2(3) NOT NULL`
   - `LastLoginAtUtc datetime2(3) NULL`
2. **`RefreshToken`**
   - `Id uniqueidentifier PK`, `UserId uniqueidentifier FK -> ApplicationUser`
   - `TokenHash nvarchar(128) NOT NULL` (SHA-256 hex/base64, never plaintext), `TokenFamilyId uniqueidentifier NOT NULL`
   - `ExpiresAtUtc datetime2(3) NOT NULL`, `CreatedAtUtc datetime2(3) NOT NULL`, `RevokedAtUtc datetime2(3) NULL`, `ReplacedByTokenHash nvarchar(128) NULL`
3. **`ClinicSettings`** (Single-row clinic profile + future branch hook)
   - `Id uniqueidentifier PK`, `ClinicName nvarchar(150) NOT NULL`, `Phone nvarchar(30)`, `Address nvarchar(300)`, `DefaultSlotMinutes int NOT NULL DEFAULT 30`, `CurrencyCode varchar(3) NOT NULL DEFAULT 'EGP'`, `TaxRatePercent decimal(5,2) NOT NULL DEFAULT 0`
4. **`Doctor`**
   - `Id uniqueidentifier PK`, `UserId uniqueidentifier FK UNIQUE -> ApplicationUser`
   - `Specialization nvarchar(100) NOT NULL`, `LicenseNumber nvarchar(50) NOT NULL UNIQUE`, `ConsultationFee decimal(18,2) NOT NULL CHECK (ConsultationFee >= 0)`, `Bio nvarchar(1000) NULL`, `IsActive bit NOT NULL DEFAULT 1`
5. **`Employee`**
   - `Id uniqueidentifier PK`, `UserId uniqueidentifier FK UNIQUE -> ApplicationUser`
   - `JobTitle nvarchar(100) NOT NULL`, `Department nvarchar(100) NULL`, `HireDate date NOT NULL`, `BaseSalary decimal(18,2) NOT NULL CHECK (BaseSalary >= 0)`, `Phone nvarchar(30) NULL`, `IsActive bit NOT NULL DEFAULT 1`
6. **`DoctorSchedule`**
   - `Id uniqueidentifier PK`, `DoctorId uniqueidentifier FK -> Doctor`
   - `DayOfWeek tinyint NOT NULL CHECK (DayOfWeek BETWEEN 0 AND 6)`, `StartTime time(0) NOT NULL`, `EndTime time(0) NOT NULL`, `SlotDurationMinutes int NOT NULL CHECK (SlotDurationMinutes BETWEEN 10 AND 120)`, `IsActive bit NOT NULL DEFAULT 1`
   - `CHECK (EndTime > StartTime)`
7. **`DoctorTimeOff`**
   - `Id uniqueidentifier PK`, `DoctorId uniqueidentifier FK -> Doctor`
   - `StartDateTimeUtc datetime2(3) NOT NULL`, `EndDateTimeUtc datetime2(3) NOT NULL`, `Reason nvarchar(300) NULL`
   - `CHECK (EndDateTimeUtc > StartDateTimeUtc)`

### 2.2 Patient & Scheduling Tables
8. **`Patient`**
   - `Id uniqueidentifier PK`, `PatientCode nvarchar(20) NOT NULL UNIQUE`
   - `FullName nvarchar(150) NOT NULL`, `Phone nvarchar(30) NOT NULL`, `Email nvarchar(150) NULL`, `NationalId nvarchar(30) NULL`
   - `DateOfBirth date NOT NULL`, `Gender tinyint NOT NULL`, `BloodType varchar(5) NULL`, `Address nvarchar(300) NULL`
   - `EmergencyContactName nvarchar(150) NULL`, `EmergencyContactPhone nvarchar(30) NULL`
   - `Allergies nvarchar(1000) NULL`, `ChronicConditions nvarchar(1000) NULL`, `Notes nvarchar(1000) NULL`
   - `IsDeleted bit NOT NULL DEFAULT 0`, `DeletedAtUtc datetime2(3) NULL`, `CreatedAtUtc datetime2(3) NOT NULL`, `UpdatedAtUtc datetime2(3) NULL`
9. **`Appointment`**
   - `Id uniqueidentifier PK`, `PatientId uniqueidentifier FK -> Patient`, `DoctorId uniqueidentifier FK -> Doctor`
   - `StartTimeUtc datetime2(3) NOT NULL`, `EndTimeUtc datetime2(3) NOT NULL`, `DurationMinutes int NOT NULL CHECK (DurationMinutes BETWEEN 10 AND 240)`
   - `Status tinyint NOT NULL` (`1=Scheduled, 2=Confirmed, 3=CheckedIn, 4=Completed, 5=Cancelled, 6=NoShow`)
   - `Reason nvarchar(300) NULL`, `Notes nvarchar(1000) NULL`, `CancellationReason nvarchar(300) NULL`
   - `CreatedByUserId uniqueidentifier FK -> ApplicationUser`, `CreatedAtUtc datetime2(3) NOT NULL`, `UpdatedAtUtc datetime2(3) NULL`, `RowVersion rowversion`
   - `CHECK (EndTimeUtc > StartTimeUtc)`

### 2.3 Clinical, Dental Chart & Attachment Tables
10. **`MedicalRecord`**
    - `Id uniqueidentifier PK`, `PatientId uniqueidentifier FK -> Patient`, `DoctorId uniqueidentifier FK -> Doctor`, `AppointmentId uniqueidentifier NULL FK -> Appointment`
    - `ChiefComplaint nvarchar(500) NOT NULL`, `ExaminationFindings nvarchar(2000) NULL`, `ClinicalNotes nvarchar(4000) NULL`
    - `IsFinalized bit NOT NULL DEFAULT 0`, `FinalizedAtUtc datetime2(3) NULL`, `CreatedAtUtc datetime2(3) NOT NULL`, `RowVersion rowversion`
11. **`MedicalRecordAddendum`**
    - `Id uniqueidentifier PK`, `MedicalRecordId uniqueidentifier FK -> MedicalRecord`, `DoctorId uniqueidentifier FK -> Doctor`
    - `Note nvarchar(2000) NOT NULL`, `CreatedAtUtc datetime2(3) NOT NULL`
12. **`Diagnosis`**
    - `Id uniqueidentifier PK`, `MedicalRecordId uniqueidentifier FK -> MedicalRecord`
    - `Code nvarchar(20) NULL` (optional ICD-10/dental code), `Title nvarchar(200) NOT NULL`, `Description nvarchar(1000) NULL`
    - `FdiToothCode int NULL FK -> ToothCatalog`, `SurfaceCode varchar(2) NULL FK -> SurfaceCatalog`
13. **`ToothCatalog`** (Seeded ISO 3950 reference: 32 permanent `11–48` + 20 primary `51–85`)
    - `FdiCode int PK`, `DentitionType tinyint NOT NULL` (`1=Permanent, 2=Primary`), `Quadrant tinyint NOT NULL`, `Arch tinyint NOT NULL` (`1=Maxillary, 2=Mandibular`), `ToothName nvarchar(80) NOT NULL`, `IsAnterior bit NOT NULL`
14. **`SurfaceCatalog`** (Seeded: `M, D, O, I, B, L, P, F`)
    - `SurfaceCode varchar(2) PK`, `SurfaceName nvarchar(30) NOT NULL`
15. **`PatientToothStatus`**
    - `Id uniqueidentifier PK`, `PatientId uniqueidentifier FK -> Patient`, `FdiCode int FK -> ToothCatalog`
    - `StructuralStatus tinyint NOT NULL` (`1=Present, 2=Missing, 3=Extracted, 4=Impacted, 5=Implant, 6=Crown, 7=RootCanalTreated`)
    - `UpdatedByDoctorId uniqueidentifier FK -> Doctor`, `UpdatedAtUtc datetime2(3) NOT NULL`
    - `UNIQUE (PatientId, FdiCode)`
16. **`ToothCondition`** (Append-only odontogram history + active chart state)
    - `Id uniqueidentifier PK`, `PatientId uniqueidentifier FK -> Patient`, `FdiCode int FK -> ToothCatalog`, `SurfaceCode varchar(2) NULL FK -> SurfaceCatalog`
    - `DoctorId uniqueidentifier FK -> Doctor`, `MedicalRecordId uniqueidentifier NULL FK -> MedicalRecord`, `TreatmentItemId uniqueidentifier NULL FK -> TreatmentItem`
    - `ConditionType tinyint NOT NULL` (`Caries, Filling, Crown, RootCanal, Fracture, Sealant, Mobility, Abscess, Other`)
    - `ConditionStatus tinyint NOT NULL` (`1=Existing, 2=Planned, 3=Completed, 4=Resolved`)
    - `Material nvarchar(60) NULL`, `Notes nvarchar(500) NULL`, `RecordedAtUtc datetime2(3) NOT NULL`
17. **`PatientAttachment`**
    - `Id uniqueidentifier PK`, `PatientId uniqueidentifier FK -> Patient`, `MedicalRecordId uniqueidentifier NULL FK -> MedicalRecord`, `UploadedByUserId uniqueidentifier FK -> ApplicationUser`
    - `Category tinyint NOT NULL` (`1=XRay, 2=LabReport, 3=Consent, 4=Other`), `OriginalFileName nvarchar(255) NOT NULL`, `StoredFileName nvarchar(255) NOT NULL UNIQUE`, `ContentType nvarchar(100) NOT NULL`, `FileSizeBytes bigint NOT NULL CHECK (FileSizeBytes > 0)`, `Notes nvarchar(500) NULL`, `IsDeleted bit NOT NULL DEFAULT 0`, `UploadedAtUtc datetime2(3) NOT NULL`

### 2.4 Treatment Plans, Prescriptions & Billing Tables
18. **`Procedure`**
    - `Id uniqueidentifier PK`, `Code nvarchar(20) NOT NULL UNIQUE`, `Name nvarchar(150) NOT NULL`, `Category nvarchar(80) NOT NULL`, `DefaultPrice decimal(18,2) NOT NULL CHECK (DefaultPrice >= 0)`, `EstimatedMinutes int NOT NULL CHECK (EstimatedMinutes > 0)`, `RequiresTooth bit NOT NULL DEFAULT 1`, `IsActive bit NOT NULL DEFAULT 1`
19. **`TreatmentPlan`**
    - `Id uniqueidentifier PK`, `PatientId uniqueidentifier FK -> Patient`, `DoctorId uniqueidentifier FK -> Doctor`
    - `Title nvarchar(200) NOT NULL`, `Notes nvarchar(1000) NULL`, `Status tinyint NOT NULL` (`Draft, Proposed, Approved, InProgress, Completed, Cancelled`), `CreatedAtUtc datetime2(3) NOT NULL`, `UpdatedAtUtc datetime2(3) NULL`, `RowVersion rowversion`
20. **`TreatmentItem`**
    - `Id uniqueidentifier PK`, `TreatmentPlanId uniqueidentifier FK -> TreatmentPlan`, `ProcedureId uniqueidentifier FK -> Procedure`
    - `FdiCode int NULL FK -> ToothCatalog`, `SurfaceCode varchar(2) NULL FK -> SurfaceCatalog`
    - `UnitPriceSnapshot decimal(18,2) NOT NULL CHECK (UnitPriceSnapshot >= 0)`, `Quantity int NOT NULL DEFAULT 1 CHECK (Quantity >= 1)`, `DiscountAmount decimal(18,2) NOT NULL DEFAULT 0 CHECK (DiscountAmount >= 0)`
    - `Status tinyint NOT NULL` (`Pending, Scheduled, InProgress, Completed, Cancelled`), `CompletedAtUtc datetime2(3) NULL`, `AppointmentId uniqueidentifier NULL FK -> Appointment`
21. **`Prescription`** & **`PrescriptionItem`**
    - `Prescription`: `Id PK`, `PatientId FK`, `DoctorId FK`, `AppointmentId NULL FK`, `MedicalRecordId NULL FK`, `Notes nvarchar(500)`, `IssuedAtUtc datetime2(3)`
    - `PrescriptionItem`: `Id PK`, `PrescriptionId FK`, `MedicationName nvarchar(150)`, `Dosage nvarchar(100)`, `Frequency nvarchar(100)`, `Duration nvarchar(100)`, `Instructions nvarchar(300)`
22. **`Invoice`**
    - `Id uniqueidentifier PK`, `InvoiceNumber nvarchar(30) NOT NULL UNIQUE`, `PatientId uniqueidentifier FK -> Patient`, `TreatmentPlanId uniqueidentifier NULL FK -> TreatmentPlan`
    - `Subtotal decimal(18,2) NOT NULL`, `DiscountAmount decimal(18,2) NOT NULL DEFAULT 0`, `TaxAmount decimal(18,2) NOT NULL DEFAULT 0`, `TotalAmount decimal(18,2) NOT NULL`, `PaidAmount decimal(18,2) NOT NULL DEFAULT 0`
    - `Status tinyint NOT NULL` (`Draft, Issued, PartiallyPaid, Paid, Voided`), `IssuedAtUtc datetime2(3) NULL`, `DueDate date NULL`, `VoidReason nvarchar(300) NULL`, `CreatedByUserId uniqueidentifier FK`, `CreatedAtUtc datetime2(3) NOT NULL`, `RowVersion rowversion`
    - `CHECK (TotalAmount >= 0 AND PaidAmount >= 0 AND PaidAmount <= TotalAmount)`
23. **`InvoiceItem`**
    - `Id uniqueidentifier PK`, `InvoiceId uniqueidentifier FK -> Invoice`, `TreatmentItemId uniqueidentifier NULL FK -> TreatmentItem`, `ProcedureId uniqueidentifier FK -> Procedure`
    - `Description nvarchar(200) NOT NULL`, `FdiCode int NULL`, `Quantity int NOT NULL CHECK (Quantity >= 1)`, `UnitPrice decimal(18,2) NOT NULL CHECK (UnitPrice >= 0)`, `DiscountAmount decimal(18,2) NOT NULL DEFAULT 0`, `LineTotal decimal(18,2) NOT NULL CHECK (LineTotal >= 0)`
24. **`Payment`**
    - `Id uniqueidentifier PK`, `InvoiceId uniqueidentifier FK -> Invoice`, `Amount decimal(18,2) NOT NULL CHECK (Amount > 0)`
    - `PaymentMethod tinyint NOT NULL` (`Cash, Card, BankTransfer, MobileWallet`), `ReferenceNumber nvarchar(100) NULL`, `Notes nvarchar(300) NULL`, `PaidAtUtc datetime2(3) NOT NULL`, `RecordedByUserId uniqueidentifier FK -> ApplicationUser`
25. **`AuditLog`**
    - `Id uniqueidentifier PK`, `UserId uniqueidentifier NULL`, `UserEmail nvarchar(150) NULL`, `Action nvarchar(80) NOT NULL`, `EntityName nvarchar(80) NOT NULL`, `EntityId nvarchar(80) NULL`, `OldValuesJson nvarchar(max) NULL`, `NewValuesJson nvarchar(max) NULL`, `IpAddress nvarchar(45) NULL`, `OccurredAtUtc datetime2(3) NOT NULL`

---

## 3. Relationship & Delete Behavior Policy

Because SQL Server forbids multiple cascade paths (e.g., `Patient -> Appointment` and `Patient -> MedicalRecord -> Appointment`), **use `DeleteBehavior.Restrict` (or `NoAction`) by default across clinical, financial, and staff foreign keys**, with `Cascade` allowed only on owned child value collections:
- `Cascade`: `RefreshToken` (on `User`), `DoctorSchedule` (on `Doctor`), `PrescriptionItem` (on `Prescription`), `InvoiceItem` (on `Invoice` while `Draft`).
- `Restrict`: `Patient`, `Doctor`, `Appointment`, `MedicalRecord`, `TreatmentPlan`, `Invoice`, `Payment`, `ToothCatalog`, `SurfaceCatalog`—preserving complete clinical and financial audit history.

---

## 4. Indexing Strategy

| Table | Index Definition | Purpose |
| :--- | :--- | :--- |
| `Patient` | `IX_Patients_Phone` (`Phone`), `IX_Patients_FullName` (`FullName`), `UX_Patients_PatientCode` (`PatientCode`) | Fast reception search & lookup |
| `Patient` | `UX_Patients_NationalId` (`NationalId`) `WHERE NationalId IS NOT NULL AND IsDeleted = 0` | Filtered unique National ID |
| `Appointment` | `IX_Appointments_Doctor_Start_End` (`DoctorId`, `StartTimeUtc`, `EndTimeUtc`) `INCLUDE (Status)` | Fast overlap checks & doctor calendar queries |
| `Appointment` | `IX_Appointments_Patient_Start` (`PatientId`, `StartTimeUtc DESC`) | Patient visit history |
| `ToothCondition` | `IX_ToothConditions_Patient_Fdi_Date` (`PatientId`, `FdiCode`, `RecordedAtUtc DESC`) | Instant odontogram rendering & per-tooth timeline |
| `Invoice` | `IX_Invoices_Patient_Status` (`PatientId`, `Status`), `IX_Invoices_IssuedAt` (`IssuedAtUtc`) | Patient balances & revenue reports |
| `InvoiceItem` | `UX_InvoiceItems_TreatmentItemId` (`TreatmentItemId`) `WHERE TreatmentItemId IS NOT NULL` | Prevents billing the same `TreatmentItem` twice (`BR-FIN-04`) |
| `Payment` | `IX_Payments_Invoice_PaidAt` (`InvoiceId`, `PaidAtUtc DESC`) | Payment reconciliation & revenue time-series |
| `AuditLog` | `IX_AuditLogs_OccurredAt` (`OccurredAtUtc DESC`), `IX_AuditLogs_Entity` (`EntityName`, `EntityId`) | Audit queries |

---

## 5. Migration & Seeding Strategy

1. **EF Core Code-First Migrations** stored in `DentalClinic.Infrastructure/Persistence/Migrations/` with explicit `IEntityTypeConfiguration<T>` classes.
2. **Idempotent Startup Seeding (`DbSeeder`):**
   - Seed `ApplicationRole`s (`Admin`, `Receptionist`, `Doctor`, `Accountant`).
   - Seed `ToothCatalog` (all 52 FDI teeth: `11–18, 21–28, 31–38, 41–48, 51–55, 61–65, 71–75, 81–85`).
   - Seed `SurfaceCatalog` (`M, D, O, I, B, L, P, F`).
   - Seed default `ClinicSettings` and starter dental `Procedure` catalog (Consultation, Composite Filling, Root Canal Treatment, Extraction, Scaling & Polishing, Crown, Panoramic X-Ray) if empty.
   - Seed initial `Admin` account from configuration (`SeedAdmin` via User Secrets / Env Vars in dev—never hardcoded credentials in source).
3. **Global Soft-Delete Query Filters:** Applied cleanly on `Patient` and `PatientAttachment` (`HasQueryFilter(e => !e.IsDeleted)`).
