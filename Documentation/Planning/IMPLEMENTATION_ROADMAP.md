# Implementation Roadmap — Dental Clinic Management System (DCMS)

> **Methodology:** Iterative, phase-gated delivery aligned with Section 12 of the Master Prompt. Every coding phase concludes with build verification (`dotnet build`), EF migration checks, and automated xUnit tests (`dotnet test`).

---

## Phase Overview (16 Phases)

| Phase | Title | Key Deliverables & Exit Criteria | Status |
| :---: | :--- | :--- | :---: |
| **1** | **Research & Competitor Analysis** | 5 verified research docs in `Documentation/Research/` | **Done** |
| **2** | **Requirements Engineering** | `PROJECT_OVERVIEW`, `FUNCTIONAL_REQUIREMENTS`, `NON_FUNCTIONAL_REQUIREMENTS`, `USER_ROLES_AND_PERMISSIONS`, `BUSINESS_RULES` | **Done** |
| **3** | **System Architecture** | `SYSTEM_ARCHITECTURE.md`, ADRs, Clean Architecture blueprint | **Done** |
| **4** | **Database Design & ERD** | `ERD.md`, `DATABASE_DESIGN.md` with constraints & indexes | **Done** |
| **5** | **API Specification** | `API_SPECIFICATION.md` covering all modules, DTOs, roles, errors | **Done** |
| **6** | **Solution Setup** | `DentalClinic/DentalClinic.slnx` (`net8.0` LTS), 4 Clean Architecture projects + `DentalClinic.Tests`, Global Exception Middleware (`ProblemDetails`), Serilog, Swagger, EF Core `InitialCreate` migration & `DbSeeder` (`ToothCatalog`, `SurfaceCatalog`, `Roles`) | **Done** |
| **7** | **Authentication & Authorization** | `ApplicationUser`, `RefreshToken` rotation, `TokenService`, `/api/auth/*`, `/api/users`, `/api/employees`, `AuditLog` | **Done** |
| **8** | **Patient & Doctor Management** | `Patient` CRUD + search/pagination + medical alerts, OWASP magic-byte `PatientAttachment` upload/download, `Doctor` + `DoctorSchedule` + `DoctorTimeOff` + availability endpoint | **Done** |
| **9** | **Appointment Management** | Overlap/schedule/time-off engine, `sp_getapplock` concurrency safety, `AppointmentStatus` state machine | **Done** |
| **10** | **Medical Records & Dental Chart (Odontogram)** | Immutable `MedicalRecord` + `MedicalRecordAddendum` + `Diagnosis`, FDI `PatientToothStatus` + surface-level `ToothCondition` API & history | **Done** |
| **11** | **Treatment Plans & Prescriptions** | `Procedure` catalog, `TreatmentPlan` + `TreatmentItem` (price snapshotting + tooth link + auto odontogram completion), `Prescription` + `PrescriptionItem` | **Done** |
| **12** | **Invoices & Payments** | `Invoice` + `InvoiceItem` (anti-double-billing index), transactional `Payment` posting, balance guards, printable invoice endpoint | **Done** |
| **13** | **Dashboard & Reports** | Role-scoped `/api/reports/dashboard`, monthly/yearly `/api/reports/revenue`, `/api/reports/doctors`, `/api/audit-logs` | **Done** |
| **14** | **Testing & Quality Assurance** | xUnit unit tests (domain + validators + OWASP file storage) & integration workflow tests | **Done** |
| **15** | **Frontend Integration** | React 18 + TypeScript + Vite SPA (`DentalClinic/client/`), JWT refresh interceptor, RBAC routes, interactive 52-tooth FDI SVG odontogram, availability slot booking, printable invoices | **Done (Source Complete; Build via Node/Docker)** |
| **16** | **Deployment & Final Documentation** | `Dockerfile` (API + Client), `docker-compose.yml`, `README.md`, `DentalClinic.http`, `DentalClinic.postman_collection.json` | **Done** |

---

## Key Risks & Mitigation Plan

1. **SQL Server LocalDB Sandbox/Environment Issue:** During Phase 0 workspace inspection, `sqllocaldb info` threw a registry access error inside the sandbox.
   - *Mitigation:* Verify SQL Server Express / full SQL Server / LocalDB outside sandbox or Docker SQL Server before Phase 6 migration execution.
2. **Workspace Co-location:** `C:\Users\reda\OneDrive\Desktop\Project` contains existing unrelated projects (`CompanyManagementAPI`, `CompanyManagement.Api`, `TeamPulse`, `portfolio`).
   - *Mitigation:* Keep all existing directories untouched; place the new `DentalClinic.sln` inside a dedicated subfolder (or confirm root placement) after user approval.
3. **Odontogram Frontend Complexity:** Building a custom anatomical 52-tooth SVG from scratch can consume significant frontend sprint time.
   - *Mitigation:* Design clean backend FDI JSON contracts now so React/Angular teams can either wrap an open-source SVG odontogram (`react-odontogram` / `care_dental_fe`) or build a focused surface-diagram component cleanly.
4. **Concurrency & Financial Race Conditions:** Double-booking or concurrent partial payments exceeding balance.
   - *Mitigation:* Enforce `sp_getapplock` + `IsolationLevel.Serializable` + `RowVersion` + DB `CHECK` constraints, verified via parallel integration tests in Phase 9 & 12.
