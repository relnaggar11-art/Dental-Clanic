# Research and References — Dental Clinic Management System (DCMS)

> **Project:** Dental Clinic Management System (DCMS) — DEPI Graduation Project  
> **Phase:** Phase Zero — Research & Competitor Analysis  
> **Note on Evidence:** Every external platform, open-source repository, and standard listed below is backed by a verified URL from Phase Zero research. Where details could not be directly inspected from source code (e.g., proprietary SaaS internals), they are explicitly marked as *publicly documented* or *architectural inference*.

---

## 1. Research Objectives

1. Understand how established commercial and open-source Dental Practice Management Systems (PMS) structure daily clinical, administrative, and financial workflows.
2. Evaluate open-source repositories—especially ASP.NET Core / C# systems and interactive FDI odontogram implementations—for architecture quality, data modeling, security, and maintainability.
3. Identify UI/UX conventions used in dental dashboards, appointment schedulers, and odontograms (e.g., Red/Blue charting semantics, dual-layer charting).
4. Establish evidence-based recommendations for DCMS requirements, database design, Clean Architecture, and frontend selection.

---

## 2. Commercial & Open-Source Dental Platforms Researched

| Platform / Product | Category | Deployment / Stack | Primary Source URLs |
| :--- | :--- | :--- | :--- |
| **Open Dental** | Open-source / Commercial Dental PMS (GPL v2+) | C# / .NET Framework (WinForms), MySQL / MariaDB | [opendental.com/manual/modules.html](https://www.opendental.com/manual/modules.html)<br>[opendental.com/manual/appts.html](https://www.opendental.com/manual/appts.html)<br>[opendental.com/manual/account.html](https://www.opendental.com/manual/account.html)<br>[opendental.com/manual/manage.html](https://www.opendental.com/manual/manage.html)<br>[github.com/OpenDental/OpenDental](https://github.com/OpenDental/OpenDental) |
| **Dentrix** | Enterprise / Classic Commercial PMS | On-premise Windows server (and Dentrix Ascend cloud hybrid) | [dentrix.com](https://www.dentrix.com) |
| **CareStack** | Modern Cloud-Native Enterprise PMS | Multi-module Cloud SaaS | [carestack.com](https://www.carestack.com) |
| **Curve Dental** | Browser-Based Cloud-Native PMS | True web-browser Cloud SaaS | [curvedental.com](https://www.curvedental.com) |
| **Odoo Healthcare (OCA `vertical-medical` & Dental Apps)** | Modular ERP Medical Suite | Python / Odoo ORM / OWL | [github.com/OCA/vertical-medical](https://github.com/OCA/vertical-medical) |

---

## 3. Open-Source GitHub Repositories Researched

### 3.1 .NET / ASP.NET Core Dental & Architecture Repositories

| Repository | Stack | Focus / Relevance | Source URL |
| :--- | :--- | :--- | :--- |
| **ViolettaNcl / DentalClinic** | ASP.NET Core, C#, EF Core, SQL Server, JWT | Clean Architecture dental clinic system with patients, appointments, admin dashboard | [github.com/ViolettaNcl/DentalClinic](https://github.com/ViolettaNcl/DentalClinic) |
| **datacrud / dental-chamber** | ASP.NET Web API, C#, AngularJS | Prescriptions, clinical records, history, lightweight dental supply inventory | [github.com/datacrud/dental-chamber](https://github.com/datacrud/dental-chamber) |
| **simantaturja / DentalCare** | ASP.NET, C# | Academic dental reservation and clinic management | [github.com/simantaturja/DentalCare](https://github.com/simantaturja/DentalCare) |
| **mohamedgeemi / DPPD-Dental-Clinic-Management-System** | C#, Entity Framework, SQL Server | University pediatric & preventive dentistry department system | [github.com/mohamedgeemi/DPPD-Dental-Clinic-Management-System](https://github.com/mohamedgeemi/DPPD-Dental-Clinic-Management-System) |
| **jasontaylordev / CleanArchitecture** | .NET / ASP.NET Core, EF Core, MediatR, FluentValidation | MIT-licensed Clean Architecture reference template (`ValidationBehaviour`, CQRS, testing) | [github.com/jasontaylordev/CleanArchitecture](https://github.com/jasontaylordev/CleanArchitecture) |
| **ardalis / CleanArchitecture** | .NET / ASP.NET Core, EF Core | Clean Architecture reference template (Domain Events, Guard Clauses, Specifications) | [github.com/ardalis/CleanArchitecture](https://github.com/ardalis/CleanArchitecture) |

### 3.2 Modern Cross-Stack Dental & Odontogram Repositories

| Repository | Stack | Focus / Relevance | Source URL |
| :--- | :--- | :--- | :--- |
| **clawnify / OpenDentist** | React 19, TypeScript, Tailwind, Hono, SQLite/D1 | Multi-room agenda, clinical notes, treatment plans, billing, FDI charting (`react-odontogram`) | [github.com/clawnify/OpenDentist](https://github.com/clawnify/OpenDentist) |
| **abinauv / dental-erp** | Next.js 16, Prisma, MySQL, Docker | Dental ERP with medical history, dental charts, appointments, GST billing, patient portal | [github.com/abinauv/dental-erp](https://github.com/abinauv/dental-erp) |
| **hannes-wan / dental-ark-official** | Local-first Community Edition PMS | Patient flows, scheduling, backups, billing, FDI charting | [github.com/hannes-wan/dental-ark-official](https://github.com/hannes-wan/dental-ark-official) |
| **keusuanl / DentalFlow** | Python, FastAPI, PostgreSQL, Docker/AWS | Single-tenant dental workflow architecture | [github.com/keusuanl/DentalFlow](https://github.com/keusuanl/DentalFlow) |
| **ohcnetwork / care_dental_fe** | Frontend TypeScript Plugin (CARE) | 32-tooth permanent + primary FDI/Universal odontogram, brush tools, keyboard accessibility | [github.com/ohcnetwork/care_dental_fe](https://github.com/ohcnetwork/care_dental_fe) |
| **ZoliQua / React-Advanced-Odontogram** & **Angular-Advanced-Odontogram** | React / Angular + TypeScript | FDI, Universal, Palmer numbering; perio charting; ICDAS; HL7 FHIR R4 mapping | [github.com/ZoliQua/React-Advanced-Odontogram](https://github.com/ZoliQua/React-Advanced-Odontogram)<br>[github.com/ZoliQua/Angular-Advanced-Odontogram](https://github.com/ZoliQua/Angular-Advanced-Odontogram) |
| **Ahmed-Almohamed / basma-dental-clinic** | React, TypeScript, Cloudflare Workers/D1 | Arabic/RTL dental clinic app with permanent/primary FDI odontogram & payment tracking | [github.com/Ahmed-Almohamed/basma-dental-clinic](https://github.com/Ahmed-Almohamed/basma-dental-clinic) |
| **dumcep / DentChart** | Next.js, TypeScript, Supabase (PostgreSQL) | Digital anamnesis, calendar scheduling, custom SVG odontogram serialized via JSONB | [github.com/dumcep/DentChart](https://github.com/dumcep/DentChart) |

---

## 4. Technical Standards & Security References

1. **ISO 3950 / FDI World Dental Federation Notation:** Two-digit tooth numbering system (Quadrants 1–4 for permanent teeth `11–48`; Quadrants 5–8 for primary/deciduous teeth `51–85`) and anatomical tooth surfaces (`M` Mesial, `D` Distal, `O` Occlusal, `I` Incisal, `B` Buccal, `L` Lingual, `P` Palatal, `F` Facial).
2. **OWASP File Upload Cheat Sheet:** Allow-list file extensions, binary signature (magic-byte) validation, cryptographically random server-generated filenames (`Path.GetRandomFileName()`), storage outside web root, and strict request size limits ([owasp.org](https://owasp.org)).

---

## 5. Research Synthesis & Conclusions

### 5.1 Features Worth Adopting Immediately
- **FDI (ISO 3950) Tooth + Surface Charting Model:** Supporting permanent (`11–48`) and primary (`51–85`) teeth plus surface-level tracking (`M, D, O, I, B, L, P`) and dual clinical state (`Existing`, `Planned`, `Completed`) inspired by Open Dental, `care_dental_fe`, and `React/Angular-Advanced-Odontogram`.
- **Treatment Plan Lifecycle with Price Snapshotting:** Inspired by Open Dental's Active / Inactive / Saved plan workflow—storing procedure unit prices on `TreatmentItem` at creation time so historical quotes and invoices remain immune to later catalog price updates.
- **Unified Single-Window Contextual Navigation:** Inspired by CareStack and Curve Dental (avoiding Dentrix's fragmented multi-window popup model) so doctors and receptionists move smoothly between patient profile, odontogram, visits, and billing.
- **Role-Segmented Dashboards & Audit Trail:** Clear separation between clinical access (Doctor), front-desk scheduling (Receptionist), financial operations (Accountant), and clinic administration (Admin).

### 5.2 Distinguishing Features for a DEPI Graduation Project
1. **Surface-Granular FDI Odontogram API + Historical Timeline:** Most student dental projects only track `ToothNumber` as a string on a procedure. Tracking tooth state + surface conditions + linked procedures/diagnoses provides an authentic clinical differentiator.
2. **Double-Booked / Concurrency-Safe Appointment Engine:** Enforcing working hours, doctor time-off blocks, and overlap prevention (`StartA < EndB AND EndA > StartB`) inside serializable/locked database transactions.
3. **Immutable Clinical & Financial History:** Completed medical records cannot be silently overwritten (use addendum/revision pattern), and invoices/payments enforce backend-computed balances inside DB transactions.
4. **Future Multi-Branch Readiness (Without Multi-Tenant Complexity):** Adding a single `ClinicSettings` / optional `BranchId` readiness hook without introducing SaaS tenant isolation overhead.

### 5.3 Features Deliberately Excluded from Core Scope (V1)
- **Automated Insurance Clearinghouse / EDI Claims (Open Dental / Dentrix):** Out of scope for a single Egyptian dental clinic MVP; adds heavy regulatory and external API complexity.
- **Full Perio 6-Point Pocket Depth Probing Grid (Open Dental):** Nice future extension, but surface + whole-tooth charting covers 95% of general dentistry needs cleanly.
- **Full ERP Supply Chain & Vendor Accounting (Odoo):** Out of scope for V1; inventory management is kept as an optional Phase 2 enhancement.
- **Multi-Tenant SaaS Billing & Onboarding:** Explicitly excluded; DCMS targets one clinic with multiple doctors and staff.

### 5.4 Recommended Architectural & Database Adjustments
1. **Add `ToothCatalog` & `SurfaceCatalog` Reference Entities + `PatientToothStatus` & `ToothCondition`:** Refined from the initial entity list so the dental chart has a normalized, queryable relational backbone rather than an unstructured JSON blob.
2. **Add `AppointmentId` (nullable FK) to `MedicalRecord` and `TreatmentItem`:** Links clinical visits directly to the appointment lifecycle.
3. **Add `InvoiceItem` entity:** Instead of linking an `Invoice` only monolithically to a `TreatmentPlan`, allow an `Invoice` to itemize completed `TreatmentItem`s or standalone `Procedure`s with quantity, unit price, and discount—matching real dental billing workflows where patients pay per visit/procedure rather than always paying an entire multi-visit plan upfront.
4. **Skip unnecessary MediatR/Generic Repository bloat where direct Application Services + `IApplicationDbContext` (or targeted repositories) are cleaner:** Detailed in `TECHNICAL_INSPIRATION.md` and `SYSTEM_ARCHITECTURE.md`.
