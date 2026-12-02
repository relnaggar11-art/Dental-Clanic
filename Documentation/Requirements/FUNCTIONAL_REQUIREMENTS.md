# Functional Requirements — Dental Clinic Management System (DCMS)

> **Traceability:** Requirements are grouped by module (`FR-M01` through `FR-M10`) and aligned with the REST API specification and database schema.

---

## Module 1: Authentication, User & Employee Management (`FR-M01`)

| ID | Requirement | Priority |
| :--- | :--- | :--- |
| **FR-M01.1** | Users shall authenticate via email/username and password (`POST /api/auth/login`) and receive a short-lived JWT access token plus a rotating refresh token. | Must |
| **FR-M01.2** | Clients shall renew expired access tokens using a valid, unrevoked refresh token (`POST /api/auth/refresh-token`), which rotates the refresh token and revokes the previous token. | Must |
| **FR-M01.3** | Users shall log out (`POST /api/auth/logout`), revoking active refresh token(s) for the current session. | Must |
| **FR-M01.4** | Passwords shall be hashed using ASP.NET Core Identity's PBKDF2 password hasher and enforce complexity policies. | Must |
| **FR-M01.5** | `Admin` shall create, update, list, activate, and deactivate staff/user accounts (`Admin`, `Receptionist`, `Doctor`, `Accountant`) and manage non-doctor employee profiles (`Employee`). | Must |
| **FR-M01.6** | `Admin` shall trigger/reset user passwords, and authenticated users shall change their own password. | Must |
| **FR-M01.7** | Security-critical actions (login failures, account toggles, role changes, record finalizations, invoice voids, payment postings) shall be recorded in `AuditLog`. | Must |

---

## Module 2: Patient Management (`FR-M02`)

| ID | Requirement | Priority |
| :--- | :--- | :--- |
| **FR-M02.1** | Authorized staff (`Admin`, `Receptionist`, `Doctor`) shall create patient profiles (Full Name, Phone, Gender, Date of Birth, National ID/Code, Address, Emergency Contact, Blood Type, Allergies, Chronic Conditions). | Must |
| **FR-M02.2** | Authorized staff (`Admin`, `Receptionist`, `Doctor`) shall update patient demographics and contact details; medical alerts (allergies/chronic conditions) shall be editable only by `Doctor` or `Admin` (or flagged during intake and verified by `Doctor`). | Must |
| **FR-M02.3** | Staff shall search and filter patients by name, phone number, patient code, or gender with server-side pagination and sorting. | Must |
| **FR-M02.4** | Patient profile endpoint (`GET /api/patients/{id}`) shall return an aggregated summary including demographics, medical alerts, upcoming/past appointments count, active treatment plans, and outstanding financial balance (filtered by caller role). | Must |
| **FR-M02.5** | Doctors and Admins shall upload, list, view/download, and soft-delete patient attachments and dental X-rays (`PatientAttachment`) with strict file-type and size validation. | Must |

---

## Module 3: Doctor Management & Scheduling (`FR-M03`)

| ID | Requirement | Priority |
| :--- | :--- | :--- |
| **FR-M03.1** | `Admin` shall register a doctor profile linked 1-to-1 with an `ApplicationUser` holding the `Doctor` role, including specialization, license number, bio, and consultation fee. | Must |
| **FR-M03.2** | `Admin` (and optionally the `Doctor` for read) shall configure recurring weekly working schedules (`DoctorSchedule`: DayOfWeek, StartTime, EndTime, SlotDurationMinutes). | Must |
| **FR-M03.3** | `Admin` or `Doctor` shall record time-off / leave blocks (`DoctorTimeOff`: StartDateTime, EndDateTime, Reason). | Must |
| **FR-M03.4** | System shall expose an availability endpoint (`GET /api/doctors/{id}/availability?date=YYYY-MM-DD`) returning available time slots after subtracting existing active appointments and `DoctorTimeOff`. | Must |
| **FR-M03.5** | System shall provide doctor appointment lists and per-doctor performance metrics (completed visits, cancellation/no-show rates, revenue generated). | Must |

---

## Module 4: Appointment Management (`FR-M04`)

| ID | Requirement | Priority |
| :--- | :--- | :--- |
| **FR-M04.1** | `Admin` and `Receptionist` shall create appointments specifying `PatientId`, `DoctorId`, `AppointmentDate`/`StartTime`, `DurationMinutes`, and visit reason/notes. | Must |
| **FR-M04.2** | System shall prevent overlapping active appointments for the same doctor and reject bookings outside the doctor's `DoctorSchedule` or inside a `DoctorTimeOff` interval. | Must |
| **FR-M04.3** | System shall handle concurrent booking attempts safely via database-level transaction serialization / locking so two requests cannot double-book the same doctor slot. | Must |
| **FR-M04.4** | `Admin` and `Receptionist` shall reschedule or cancel appointments (with cancellation reason). | Must |
| **FR-M04.5** | System shall manage appointment status transitions: `Scheduled`, `Confirmed`, `CheckedIn`, `Completed`, `Cancelled`, `NoShow`. | Must |
| **FR-M04.6** | Staff shall filter appointments by date range, doctor, patient, or status with pagination (and calendar view payload). | Must |

---

## Module 5: Medical Records & Diagnoses (`FR-M05`)

| ID | Requirement | Priority |
| :--- | :--- | :--- |
| **FR-M05.1** | `Doctor` shall create medical records linked to a `Patient`, `Doctor`, and optionally an `Appointment`, capturing chief complaint, clinical examination findings, vital/oral notes, and treatment notes. | Must |
| **FR-M05.2** | `Doctor` shall attach one or more structured `Diagnosis` entries (optionally tied to a specific FDI tooth and surface) to a medical record. | Must |
| **FR-M05.3** | Once a medical record is marked `Finalized`, the system shall block edits or deletions to existing clinical content; follow-up corrections must be added as timestamped `MedicalRecordAddendum` entries. | Must |
| **FR-M05.4** | `Doctor` and `Admin` shall retrieve a patient's full chronological clinical visit history (`GET /api/patients/{id}/medical-records`). | Must |
| **FR-M05.5** | `Receptionist` and `Accountant` shall be strictly denied access (`403 Forbidden`) to clinical examination details, diagnoses, and doctor notes. | Must |

---

## Module 6: Dental Chart / Odontogram (`FR-M06`)

| ID | Requirement | Priority |
| :--- | :--- | :--- |
| **FR-M06.1** | System shall seed and maintain standard **FDI (ISO 3950)** tooth definitions (`ToothCatalog`: permanent `11–48` and primary/deciduous `51–85`) and anatomical surfaces (`SurfaceCatalog`: `M, D, O, I, B, L, P, F`). | Must |
| **FR-M06.2** | `Doctor` shall retrieve a patient's complete dental chart (`GET /api/patients/{id}/dental-chart`), including per-tooth structural status (`Present`, `Missing`, `Extracted`, `Impacted`, `Implant`, `Crown`, `RootCanalTreated`) and active/historical surface conditions. | Must |
| **FR-M06.3** | `Doctor` shall update a tooth's status or record surface-level conditions (`Caries`, `Filling`, `Fracture`, `Sealant`, `Abscess`, `PlannedTreatment`, etc.) with status (`Existing`, `Planned`, `Completed`) and optional material (`Composite`, `Amalgam`, `Zirconia`, etc.). | Must |
| **FR-M06.4** | Every odontogram modification shall preserve a historical audit trail (`ToothCondition` log with `RecordedByDoctorId`, `RecordedAt`, and optional `MedicalRecordId` / `TreatmentItemId`). | Must |
| **FR-M06.5** | Completing a tooth-linked `TreatmentItem` shall automatically log/transition the corresponding odontogram condition from `Planned` to `Completed` (or prompt/update atomically). | Should |

---

## Module 7: Treatment Plans & Procedures (`FR-M07`)

| ID | Requirement | Priority |
| :--- | :--- | :--- |
| **FR-M07.1** | `Admin` shall manage the clinic `Procedure` catalog (Code, Name, Category, DefaultPrice, EstimatedDurationMinutes, RequiresTooth). | Must |
| **FR-M07.2** | `Doctor` shall create multi-item `TreatmentPlan`s assigned to a `Patient` and responsible `Doctor`, including title, clinical objective, and status (`Draft`, `Proposed`, `Approved`, `InProgress`, `Completed`, `Cancelled`). | Must |
| **FR-M07.3** | Each `TreatmentItem` shall reference a `Procedure`, optional FDI `ToothCode` and `SurfaceCode`, quantity, discount, and **snapshot `UnitPrice` at creation time** so catalog price changes never alter existing plans. | Must |
| **FR-M07.4** | `Doctor` shall update individual `TreatmentItem` statuses (`Pending`, `Scheduled`, `InProgress`, `Completed`, `Cancelled`), and the system shall compute overall plan completion percentage. | Must |

---

## Module 8: Prescriptions (`FR-M08`)

| ID | Requirement | Priority |
| :--- | :--- | :--- |
| **FR-M08.1** | `Doctor` shall create prescriptions associated with a `Patient`, `Doctor`, and optional `MedicalRecord` / `Appointment`. | Must |
| **FR-M08.2** | Each prescription shall contain one or more `PrescriptionItem`s specifying medication name, dosage (e.g., `500mg`), frequency (e.g., `Every 8 hours`), duration (e.g., `5 days`), and special instructions (e.g., `After meals`). | Must |
| **FR-M08.3** | `Doctor` and `Admin` shall view a patient's chronological prescription history and printable prescription payload. | Must |

---

## Module 9: Billing and Payments (`FR-M09`)

| ID | Requirement | Priority |
| :--- | :--- | :--- |
| **FR-M09.1** | `Accountant` and `Admin` shall create invoices (`Invoice`) for a `Patient`, optionally linked to a `TreatmentPlan` and itemized with `InvoiceItem`s (referencing `TreatmentItem` or `Procedure`). | Must |
| **FR-M09.2** | All monetary totals (`Subtotal`, `DiscountAmount`, `TaxAmount`, `TotalAmount`, `PaidAmount`, `OutstandingBalance`) shall be computed exclusively by the backend using `decimal(18,2)`. | Must |
| **FR-M09.3** | `Accountant` and `Admin` shall record full or partial payments (`Payment`) specifying `Amount`, `PaymentMethod` (`Cash`, `Card`, `BankTransfer`, `MobileWallet`), `ReferenceNumber`, and `PaymentDate`. | Must |
| **FR-M09.4** | System shall reject any payment where `Amount <= 0` or `Amount > OutstandingBalance`, or against a `Voided` invoice, inside an ACID database transaction. | Must |
| **FR-M09.5** | Invoice statuses (`Draft`, `Issued`, `PartiallyPaid`, `Paid`, `Voided`) shall update automatically upon issuance and payment posting; paid/partially paid invoices cannot be silently deleted. | Must |
| **FR-M09.6** | System shall provide a structured printable invoice DTO (`GET /api/invoices/{id}/print`) suitable for frontend printing or PDF export. | Must |

---

## Module 10: Dashboard & Analytics (`FR-M10`)

| ID | Requirement | Priority |
| :--- | :--- | :--- |
| **FR-M10.1** | `Admin` shall view clinic-wide dashboard metrics: total patients, new patients (this month/range), today's appointments by status, completed vs. cancelled/no-show counts, total revenue, collected payments, and outstanding receivables (`GET /api/reports/dashboard`). | Must |
| **FR-M10.2** | `Accountant` and `Admin` shall query monthly and yearly revenue & collection reports (`GET /api/reports/revenue?granularity=monthly|yearly&from=...&to=...`). | Must |
| **FR-M10.3** | `Admin` shall view doctor performance reports: appointments handled, completion rate, procedures performed, and billed/collected revenue per doctor (`GET /api/reports/doctors`). | Must |
| **FR-M10.4** | `Receptionist` and `Doctor` shall receive role-scoped operational summaries (e.g., today's queue / personal schedule counts) without exposing restricted clinic-wide financial totals or clinical records where unauthorized. | Must |
