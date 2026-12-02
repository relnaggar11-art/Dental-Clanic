# Project Overview — Dental Clinic Management System (DCMS)

> **Program:** Digital Egypt Pioneers Initiative (DEPI) — Graduation Project  
> **Project Type:** Full-Stack Web Application (Decoupled ASP.NET Core REST API + Frontend SPA)

---

## 1. Vision & Problem Statement

Many small-to-medium dental clinics rely on fragmented paper files, spreadsheets, or legacy desktop tools that disconnect front-desk scheduling from chairside clinical charting and financial billing. This leads to double-booked appointments, lost clinical/X-ray history, forgotten treatment follow-ups, and payment discrepancies.

**Dental Clinic Management System (DCMS)** solves this by providing a centralized, role-secured web platform for **one dental clinic** operating with **multiple doctors, receptionists, accountants, and administrators**.

---

## 2. Project Scope

### 2.1 In-Scope (Core V1 System)
1. **Authentication & Staff Management:** JWT + Refresh Token authentication, password hashing, RBAC (`Admin`, `Receptionist`, `Doctor`, `Accountant`), staff/employee & user management, audit logging.
2. **Patient Management:** Demographics, medical history/alerts (allergies, chronic conditions, medications), paginated search, patient timeline, and secure X-ray/document attachments.
3. **Doctor & Schedule Management:** Doctor profiles linked to user accounts, specializations, recurring weekly working schedules, time-off/leave blocks, and slot availability calculation.
4. **Appointment Engine:** Booking, rescheduling, cancellation, check-in, completion, no-show tracking, and concurrency-safe overlap prevention.
5. **Medical Records & Diagnoses:** Visit clinical notes, diagnoses, immutable finalized records (with append-only addenda), and linked attachments.
6. **FDI Dental Chart (Odontogram):** Permanent (`11–48`) and primary (`51–85`) dentition support, tooth-level status, surface-level conditions (`M, D, O, I, B, L, P, F`), and historical change tracking.
7. **Treatment Plans & Procedures:** Procedure catalog, multi-item treatment plans linked to teeth/surfaces, price snapshotting at creation time, and item-level progress tracking.
8. **Prescriptions:** Multi-medication prescriptions with dosage, frequency, duration, and patient prescription history.
9. **Billing & Payments:** Itemized invoices (linked to treatment plans/items or standalone procedures), full/partial payments, multiple payment methods, backend-calculated balances, printable invoice view, and financial audit trail.
10. **Dashboard & Analytics:** Role-specific KPIs, daily/monthly/yearly revenue & appointment summaries, outstanding balances, and doctor performance metrics.

### 2.2 Out of Scope (V1) & Future Expansion
- **Single-Clinic Focus (No Multi-Tenant SaaS):** DCMS is explicitly designed for **one dental clinic** rather than a multi-tenant SaaS platform.
- **Future Multi-Branch Readiness:** Core entities (`ClinicSettings`, `Doctor`, `Appointment`, `Invoice`) avoid global singleton assumptions so an optional `BranchId` foreign key can be introduced cleanly in V2 if the clinic opens a second branch.
- **Deferred Optional Enhancements (Post-Core V2):** Dental supply inventory & low-stock alerts, automated WhatsApp/email reminders, server-side PDF rendering, and 6-point periodontal probing charts.

---

## 3. Stakeholders & Users

| Stakeholder | Primary Goal in DCMS |
| :--- | :--- |
| **Clinic Administrator (`Admin`)** | Configure clinic settings, manage staff/doctors/users, oversee operations, and review audit/performance reports. |
| **Front-Desk Receptionist (`Receptionist`)** | Register/search patients, verify doctor availability, book/reschedule/cancel appointments, and check patients in upon arrival. |
| **Dentist (`Doctor`)** | Review assigned schedule & patient medical alerts, examine and update the FDI dental chart, record diagnoses/records, create treatment plans, and issue prescriptions. |
| **Clinic Accountant (`Accountant`)** | Generate invoices, record full/partial payments, reconcile balances, and generate revenue/outstanding payment reports. |
