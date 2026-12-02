# DEPI Graduation Defense & Case Study Guide — DCMS

> **Project:** Dental Clinic Management System (DCMS)  
> **Stack:** ASP.NET Core 8 Web API (Clean Architecture), EF Core, SQL Server, React 18 + TypeScript (Vite), xUnit

---

## 1. Executive Elevator Pitch

DCMS replaces fragmented clinic spreadsheets and paper charts with a single, role-secured full-stack web platform for a multi-doctor dental clinic. It unifies **front-desk availability scheduling**, **FDI (ISO 3950) surface-level odontogram charting**, **immutable finalized medical records**, **price-snapshotted treatment plans**, and **ACID-transactional partial-payment billing**.

---

## 2. Top Architectural Highlights to Present

1. **Clean Architecture Verified by Automated Tests:**
   - `DentalClinic.Domain` has zero NuGet or outer-layer dependencies (`CleanArchitectureTests` verifies this at test time).
   - `DentalClinic.Application` contains business rules, DTOs, and FluentValidation rules without touching SQL Server or ASP.NET Identity directly.
   - `DentalClinic.Infrastructure` isolates EF Core, SQL Server `sp_getapplock`, Identity/JWT, and OWASP file storage.
2. **Authentic Dental Clinical Domain Modeling:**
   - Normalized 52-tooth FDI catalog (`11–48` permanent, `51–85` primary) and 8 anatomical surfaces (`M, D, O, I, B, L, P, F`).
   - Enforces anatomical rules (anterior teeth reject Occlusal `O` and use Incisal `I`; posterior teeth reject `I` and use `O`).
   - Preserves historical `ToothCondition` changes and blocks edits to finalized `MedicalRecord`s (requiring append-only `MedicalRecordAddendum`).
3. **Concurrency & Financial Integrity:**
   - `AppointmentService` acquires a transaction-scoped SQL Server `sp_getapplock` (`apt:{doctorId}:{date}`) + `IsolationLevel.Serializable` to eliminate double-booking race conditions, backed by `RowVersion` optimistic concurrency.
   - `BillingService` snapshots `Procedure.DefaultPrice` on `TreatmentItem` creation, blocks duplicate billing of the same `TreatmentItem` via a filtered unique index (`UX_InvoiceItems_TreatmentItemId`), computes all taxes/discounts/balances on the server (`decimal(18,2)`), and rejects overpayments inside a transaction.
4. **Defense-in-Depth Security:**
   - Short-lived JWT Bearer tokens + SHA-256 hashed rotating `RefreshToken`s with **token-family reuse revocation**.
   - OWASP-compliant attachment uploads (`LocalSecureFileStorageService`): extension allow-list, binary magic-byte header verification, `10 MB` cap, GUID-renamed files stored outside `wwwroot`, and `X-Content-Type-Options: nosniff` on download.

---

## 3. Recommended Live Demo Script (5 Minutes)

1. **Swagger / Auth:** Log in as `Admin` (`POST /api/auth/login`), show JWT Bearer auth, and inspect `/api/dental-chart/catalog` (52 FDI teeth + 8 surfaces).
2. **Staff & Availability (`Admin` / `Receptionist`):** Show `Doctor` weekly schedule & `DoctorTimeOff`, then call `/api/doctors/{id}/availability` and book an appointment; attempt an overlapping slot to demonstrate the `409 Conflict` `ProblemDetails` response.
3. **Chairside Clinical Flow (`Doctor`):** Open the patient workspace in the React UI (`client/`), inspect the sticky **Medical Alerts** banner, chart caries on Tooth `36` surface `O` in the **Interactive FDI Odontogram**, create a `TreatmentPlan`, complete the item, and finalize a `MedicalRecord` (then show how editing a finalized record is blocked and requires an addendum).
4. **Billing & Analytics (`Accountant` / `Admin`):** Generate an `Invoice` from the completed `TreatmentItem`, post a partial `Cash` payment (`Issued → PartiallyPaid`), attempt an overpayment (rejected `422`), complete payment (`Paid`), open the **Printable Invoice**, and review `/api/reports/dashboard` & `/api/reports/revenue`.

---

## 4. Likely Defense Q&A

- **Q: Why didn't you add Generic `IRepository<T>` + `IUnitOfWork` everywhere?**  
  *A:* EF Core's `DbContext` already implements Unit of Work and Repository semantics. Exposing `IApplicationDbContext` keeps LINQ projections, `.AsNoTracking()`, and explicit SQL transactions clean without redundant wrapper boilerplate.
- **Q: Why relational odontogram tables instead of a JSON column?**  
  *A:* Relational `ToothCatalog`, `SurfaceCatalog`, `PatientToothStatus`, and `ToothCondition` tables allow SQL foreign keys to `Diagnosis` and `TreatmentItem`, enforce surface constraints, and support cross-patient analytics queries.
- **Q: How is the system ready for future branches?**  
  *A:* Single-clinic defaults live in `ClinicSettings`, and all core entities use `Guid` keys and explicit FK boundaries so an optional `BranchId` can be added without re-architecting the layers.
