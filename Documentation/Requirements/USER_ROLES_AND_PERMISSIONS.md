# User Roles and Permissions Matrix (RBAC)

> **Security Principle:** Least Privilege. All authorization rules are enforced server-side via ASP.NET Core `[Authorize(Roles = ...)]` / Policy handlers and resource-level checks in the Application layer.

---

## 1. Role Definitions

| Role | Description | User Account Linkage |
| :--- | :--- | :--- |
| **Admin** | Clinic owner / IT administrator with full operational, configuration, user, and reporting authority. | `ApplicationUser` (optional `Employee`) |
| **Receptionist** | Front-desk coordinator managing patient registration, scheduling, check-in, and appointment status. | `ApplicationUser` + `Employee` |
| **Doctor** | Licensed dentist performing examinations, odontogram charting, diagnoses, treatment plans, and prescriptions. | `ApplicationUser` + `Doctor` |
| **Accountant** | Financial officer managing invoices, payments, balances, and financial reports. | `ApplicationUser` + `Employee` |

---

## 2. Granular Permission Matrix

**Legend:** `C` = Create | `R` = Read | `U` = Update | `D` = Soft-Delete/Deactivate | `Own` = Assigned/Created by self | `—` = Denied (`403 Forbidden`)

| Resource / Capability | Admin | Receptionist | Doctor | Accountant | Notes / Enforcement Rules |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **Clinic Settings & Procedure Catalog** | C R U D | R | R | R | Only `Admin` edits prices, clinic hours, or procedure codes. |
| **Users, Roles & Staff (`Employee`)** | C R U D | — | — | — | Only `Admin` manages accounts, activation, and password resets. |
| **Doctors & Working Schedules** | C R U D | R | R (Own Schedule/TimeOff U) | R | `Receptionist`/`Accountant` read doctor list & availability only. |
| **Patients (Demographics & Search)** | C R U D | C R U | R U (Alerts) | R (Basic Billing Info) | `Accountant` sees name/phone/code for billing, not clinical history. |
| **Patient Medical Alerts (Allergies/History)** | R U | R (Flag Only) | R U | — | Critical clinical safety data hidden from `Accountant`. |
| **Appointments** | C R U D | C R U D | R (Own), U (Complete/CheckIn note) | — | `Receptionist` & `Admin` schedule/reschedule/cancel/check-in. |
| **Medical Records & Diagnoses** | R (Audit) | — | C R U (Own, unfinalized) | — | `Receptionist` & `Accountant` strictly blocked (`403`). Finalized records immutable. |
| **Dental Chart (Odontogram)** | R | — | C R U | — | Only `Doctor` modifies clinical tooth conditions; `Admin` read-only. |
| **Patient Attachments / X-Rays** | C R D | — (or ID doc only) | C R | — | Clinical X-rays restricted to `Doctor` & `Admin`. |
| **Treatment Plans & Items** | R | R (Summary for scheduling/cost) | C R U | R (Approved costs for invoicing) | Only `Doctor` authors/modifies clinical treatment plans. |
| **Prescriptions** | R | — | C R | — | Only `Doctor` issues prescriptions; immutable once issued. |
| **Invoices & Invoice Items** | C R U (Void) | R (View balance) | — (or R own plan cost) | C R U (Void) | Only `Accountant` & `Admin` create/issue/void invoices. |
| **Payments** | C R | R (Optional receipt view) | — | C R | Only `Accountant` & `Admin` post payments; payments cannot be edited/deleted. |
| **Financial Reports (`/reports/revenue`)** | R | — | — | R | Revenue & AR reports restricted to `Admin` & `Accountant`. |
| **Doctor Performance Reports (`/reports/doctors`)** | R | — | R (Own only) | — | `Doctor` can only see their own performance stats. |
| **Security Audit Logs** | R | — | — | — | Read-only system audit trail for `Admin`. |

---

## 3. Resource-Level & Policy Enforcement Notes

1. **Doctor Scope Policy:** When a `Doctor` accesses `GET /api/medical-records` or `GET /api/appointments` without specifying `Admin` override, queries default/restrict to assigned patients or the clinic's active clinical workspace—Wait: let's specify cleanly! In a single dental clinic where a patient may see a specialist (e.g., Endodontist) after a general dentist:
   - **Recommended Policy:** A `Doctor` can view historical clinical records/odontogram of **any patient they have an active/past appointment or treatment plan with** (or configurable clinic-wide doctor clinical read for continuity of care), while **only the authoring `Doctor` (or `Admin` addendum)** can finalize/addend their own record. We will flag this exact policy choice (`Assigned-Only` vs `Shared Clinical Continuity` for doctors in the same clinic) for approval!
2. **Backend Claims Validation:** `DoctorId` and `UserId` for clinical actions (`MedicalRecord`, `Prescription`, `ToothCondition`) are resolved from the authenticated JWT `ClaimTypes.NameIdentifier` on the server—never trusted from a client-supplied `DoctorId` field when a `Doctor` submits a record.
