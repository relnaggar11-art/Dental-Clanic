# Technical Inspiration & Architecture Evaluation

> **Project:** Dental Clinic Management System (DCMS)  
> **Scope:** Critical evaluation of reference architectures, repositories, data modeling strategies, and security/concurrency patterns for ASP.NET Core + SQL Server.

---

## 1. Critical Evaluation of Open-Source References

| Reference | Quality & Architecture | Documentation & Maintenance | Security & Testing | Verdict for DCMS |
| :--- | :--- | :--- | :--- | :--- |
| **`jasontaylordev/CleanArchitecture`** ([GitHub](https://github.com/jasontaylordev/CleanArchitecture)) | High. Clean dependency rule (`Domain ← Application ← Infrastructure ← API`), MediatR pipeline behaviors for validation. MIT License. | Very well documented and actively maintained for modern .NET releases. | Good testing template (unit + integration with Respawn). | **Adopt structure & FluentValidation pipeline concepts;** avoid excessive ceremony if simple App Services suffice. |
| **`ardalis/CleanArchitecture`** ([GitHub](https://github.com/ardalis/CleanArchitecture)) | High. Strong DDD concepts (Domain Events, Guard Clauses, Specifications). MIT License. | Actively maintained; clear docs. | Good unit/functional test structure. | **Adopt Guard/Domain encapsulation ideas;** avoid forcing Specification classes for simple EF queries. |
| **`OpenDental/OpenDental`** ([GitHub](https://github.com/OpenDental/OpenDental)) | Monolithic WinForms + `OpenDentBusiness` data layer on .NET Framework 4.8 + MySQL. GPL v2+. | Extensive manual & table-by-table schema docs. | Legacy desktop trust model; direct DB connections not suitable for web APIs. | **Study domain schema & business workflows only** (cannot copy GPL code; desktop architecture not applicable). |
| **`ViolettaNcl/DentalClinic`** ([GitHub](https://github.com/ViolettaNcl/DentalClinic)) | Clean Architecture ASP.NET Core + EF Core + SQL Server + JWT. | Basic README. | Basic JWT; limited automated test depth and simplified clinical/financial schema. | **Confirms stack viability**, but DCMS requires far stronger domain modeling, concurrency checks, and test suites. |
| **`clawnify/OpenDentist`** ([GitHub](https://github.com/clawnify/OpenDentist)) | Clean TypeScript/React frontend + Hono/SQLite backend. | Good project README. | Lightweight local/edge auth; not enterprise SQL Server RBAC. | **Use as frontend UX inspiration** (agenda + `react-odontogram`), not backend architecture. |
| **`ohcnetwork/care_dental_fe`** ([GitHub](https://github.com/ohcnetwork/care_dental_fe)) | Modular TypeScript plugin with accessible SVG FDI odontogram. | Clear documentation & open-source healthcare governance. | Frontend-only plugin. | **Strong reference for FDI tooth/surface JSON contract** between backend and frontend. |

---

## 2. Key Technical Patterns Adopted for DCMS

### 2.1 Clean Architecture Without Over-Engineering
- **Strict Dependency Rule:** `Domain` (0 dependencies) ← `Application` (DTOs, Interfaces, Services, Validators) ← `Infrastructure` (EF Core, SQL Server, Identity, File Storage, Token Service) ← `API` (Controllers, Middleware, Filters).
- **Avoid Repository Bloat:** Following EF Core best practices (and the prompt's explicit guidance: *"Use Repository and Unit of Work patterns only when they provide actual value"*):
  - Expose `IApplicationDbContext` (with `DbSet<T>` and `SaveChangesAsync(CancellationToken)`) to the Application layer, **or** use targeted query/persistence abstractions where complex transactions span multiple aggregates.
  - Why? Wrapping `DbContext` in generic `IRepository<T>` hides EF Core's `Include`, `AsNoTracking`, projections (`Select`), and `BeginTransactionAsync`, adding boilerplate without real benefit.

### 2.2 Dental Chart (Odontogram) Relational Data Modeling
**Evaluated Options:**
1. *Option A — Single JSONB/NVARCHAR(MAX) Blob per Patient (like `DentChart`)*: Easy to serialize whole chart, but impossible to query across patients (e.g., *"how many root canals or caries diagnoses occurred this quarter?"*), hard to enforce referential integrity with `TreatmentItem` and `Diagnosis`, and risks overwrite race conditions.
2. *Option B — Normalized Catalog + Per-Patient Tooth & Surface History (Adopted)*:
   - `ToothCatalog` (seeded static FDI codes `11–48` permanent, `51–85` primary, arch, quadrant, anterior/posterior flag).
   - `SurfaceCatalog` (seeded static surfaces `M, D, O, I, B, L, P, F`).
   - `PatientToothStatus` (current structural status per patient+tooth: `Present`, `Missing`, `Extracted`, `Impacted`, `Implant`, `Crown`, `RootCanalTreated`).
   - `ToothCondition` (historical & active findings/changes linked to `Patient`, `ToothCatalog`, optional `SurfaceCatalog`, `Doctor`, optional `MedicalRecord`/`TreatmentItem`, condition type, status `Existing | Planned | Completed`, and timestamp).
- **Verdict:** Option B supports both **instant chart rendering** (one indexed query by `PatientId`) AND **complete historical change tracking** plus full FK links to Diagnoses and Treatment Plans.

### 2.3 Appointment Conflict Detection & Concurrency Control
An appointment `[StartTime, EndTime)` conflicts with an existing active appointment (any status except `Cancelled` and `NoShow`) for the same `DoctorId` if and only if:
$$\text{NewStart} < \text{ExistingEnd} \quad \land \quad \text{NewEnd} > \text{ExistingStart}$$
**Concurrency Safety:**
- Checking overlap in memory/EF alone is vulnerable to a **TOCTOU (Time-of-Check to Time-of-Use) race condition** if two receptionists book the same slot simultaneously.
- **Solution in SQL Server + EF Core:**
  1. Execute overlap validation + insert inside an explicit database transaction using `IsolationLevel.Serializable` (or SQL Server `sp_getapplock` keyed by `DoctorId + Date` to prevent range-lock deadlocks while serializing bookings for the same doctor).
  2. Add `RowVersion` (`byte[]` `[Timestamp]`) optimistic concurrency tokens on `Appointment`, `Invoice`, `TreatmentPlan`, and `MedicalRecord` to prevent silent lost updates on concurrent edits.

### 2.4 Financial Transaction Integrity
- Store all currency values as `decimal(18,2)` with SQL `CHECK` constraints (`UnitPrice >= 0`, `TotalAmount >= 0`, `Amount > 0`).
- **Backend-Only Calculation:** Clients never submit `Invoice.TotalAmount` or `PaidAmount` directly; the server sums `InvoiceItem`s (with server-side discounts) and `Payment`s.
- **Transactional Payment Posting:** Recording a payment runs inside an explicit EF Core transaction:
  1. Load `Invoice` (with `RowVersion` concurrency check).
  2. Recompute `OutstandingBalance = TotalAmount - Sum(Payments)`.
  3. Reject with `400 Bad Request` / `409 Conflict` if `Payment.Amount > OutstandingBalance` or invoice is `Voided`.
  4. Insert `Payment`, update `Invoice.PaidAmount` and `Invoice.Status` (`Issued` → `PartiallyPaid` → `Paid`), and write an `AuditLog` entry atomically.

### 2.5 Clinical Record Immutability
- Once a `MedicalRecord` is finalized (`IsFinalized = true`), `PUT`/`DELETE` modifications to clinical findings are blocked (`409 Conflict`).
- Corrections or follow-up observations are recorded via **append-only clinical addenda (`MedicalRecordAddendum`)** or a new visit record, preserving legal and clinical auditability.

### 2.6 Secure File Upload Pipeline (OWASP-Aligned)
For X-rays and patient attachments:
1. Enforce max upload size (e.g., 10 MB per file) via `[RequestSizeLimit]` and Kestrel/form options.
2. Allow-list extensions only: `.jpg`, `.jpeg`, `.png`, `.webp`, `.pdf`, `.dcm` (optional DICOM if needed, starting with image/PDF).
3. Validate **magic bytes** from the file stream header (e.g., PNG `89 50 4E 47`, JPEG `FF D8 FF`, PDF `25 50 44 46`).
4. Never trust client filenames; generate a random stored filename (`Guid.NewGuid()` + validated extension) and store files **outside `wwwroot`** (e.g., dedicated `App_Data/Uploads` path) served only via an authorized, role-checked download endpoint (`Content-Disposition: attachment` or safe inline image streaming with `X-Content-Type-Options: nosniff`).

---

## 3. Frontend Framework Recommendation (React vs. Angular)

Since the frontend framework is not yet finalized, here is an objective comparison for DCMS:

| Criterion | **React + TypeScript (Recommended)** | **Angular + TypeScript** |
| :--- | :--- | :--- |
| **Dental Chart Ecosystem** | Rich open-source SVG odontograms (`react-odontogram`, `React-Advanced-Odontogram`, `care_dental_fe`, `OpenDentist`). | Fewer dental-specific OSS libraries (`Angular-Advanced-Odontogram` exists as a port). |
| **Team & DEPI Learning Curve** | Faster onboarding for typical university/DEPI teams; flexible component ecosystem (Vite + Tailwind + shadcn/ui or MUI + TanStack Query). | Built-in DI, RxJS, Reactive Forms, and strict structure—great if the team already knows Angular + .NET enterprise stacks. |
| **Calendar & Dashboards** | Strong ecosystem (FullCalendar, React Big Calendar, Recharts/Chart.js). | Strong ecosystem (FullCalendar Angular, Angular Material, Ngx-Charts). |
| **Backend Independence** | Consumes REST JSON + OpenAPI/Swagger identically. | Consumes REST JSON + OpenAPI/Swagger identically. |

**Recommendation:**
- **Primary Recommendation: React + TypeScript (Vite)** if the team values faster iteration, richer open-source dental chart / UI ecosystems (`OpenDentist` / `care_dental_fe` inspiration), and lighter boilerplate.
- **Strong Alternative: Angular (v18+/v19+)** if the team already has strong Angular experience and prefers an opinionated framework mirroring ASP.NET Core's DI/services architecture.
- **Backend Commitment:** The ASP.NET Core Web API will remain **100% frontend-agnostic** (strict RESTful JSON, OpenAPI 3.0 Swagger schema, CORS configured via settings, JWT Bearer + refresh token rotation).
