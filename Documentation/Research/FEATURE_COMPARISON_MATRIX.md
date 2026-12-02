# Feature Comparison Matrix

> **Project:** Dental Clinic Management System (DCMS)  
> **Legend:** `Full` = Native core capability | `Partial` = Basic or via plugin/module | `N/A` = Out of focus / absent | `Planned (V1)` = Core DCMS MVP | `Optional (V2)` = Post-MVP enhancement

| Module / Feature | Open Dental | Dentrix | CareStack | Curve Dental | OpenDentist (OSS) | ViolettaNcl/DentalClinic (OSS) | **DCMS Target** |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **1. Patient Demographics & Search** | Full | Full | Full | Full | Full | Full | **Planned (V1)** |
| **1b. Medical History / Alerts (Allergies, Chronic Conditions)** | Full | Full | Full | Full | Partial | Partial | **Planned (V1)** |
| **2. Doctor Profiles, Specializations & Schedules** | Full | Full | Full | Full | Partial | Partial | **Planned (V1)** |
| **2b. Doctor Time-Off & Availability Calculation** | Full | Full | Full | Full | N/A | N/A | **Planned (V1)** |
| **3. Appointment Scheduling & Status Lifecycle** | Full | Full | Full | Full | Full | Full | **Planned (V1)** |
| **3b. Overlap & Concurrency Conflict Prevention** | Full | Full | Full | Full | Partial | Partial | **Planned (V1)** |
| **4. Multi-View Calendar (Day/Week/Doctor Columns)** | Full | Full | Full | Full | Full | Partial | **Planned (V1 — API)** |
| **5. Clinical Visit / Medical Records & Diagnoses** | Full | Full | Full | Full | Full | Partial | **Planned (V1)** |
| **5b. Immutable Finalized Records (Audit History)** | Full | Full | Full | Full | N/A | N/A | **Planned (V1)** |
| **5c. Secure X-Ray & Attachment Uploads** | Full | Full | Full | Full | Partial | N/A | **Planned (V1)** |
| **6. Interactive Dental Chart (Odontogram — FDI)** | Full | Full | Full | Full | Full | N/A | **Planned (V1)** |
| **6b. Surface-Level Conditions (`M, D, O, I, B, L, P`)** | Full | Full | Full | Full | Partial | N/A | **Planned (V1)** |
| **6c. Permanent + Deciduous (Primary) Dentition** | Full | Full | Full | Full | Partial | N/A | **Planned (V1)** |
| **6d. 6-Point Periodontal Pocket Charting** | Full | Full | Full | Full | N/A | N/A | **Deferred (V2+)** |
| **7. Treatment Plans (Multi-Procedure + Tooth Link)** | Full | Full | Full | Full | Full | N/A | **Planned (V1)** |
| **7b. Price Snapshot at Plan Creation** | Full | Full | Full | Full | Partial | N/A | **Planned (V1)** |
| **8. Prescriptions & Medication History** | Full | Full | Full | Full | Partial | N/A | **Planned (V1)** |
| **9. Invoices, Partial Payments & Outstanding Balances** | Full | Full | Full | Full | Full | N/A | **Planned (V1)** |
| **9b. Printable / PDF Invoice Generation** | Full | Full | Full | Full | Full | N/A | **Planned (V1 / V2)** |
| **9c. Insurance Claims & EDI Clearinghouse** | Full | Full | Full | Full | N/A | N/A | **Excluded (Out of Scope)** |
| **10. Dental Supply Inventory & Low-Stock Alerts** | N/A | N/A | Partial | N/A | N/A | N/A | **Optional (V2)** |
| **11. Automated WhatsApp / Email Reminders** | Partial | Partial | Full | Partial | N/A | N/A | **Optional (V2)** |
| **12. Role-Based Dashboards & Financial/Doctor Analytics** | Full | Full | Full | Full | Partial | Partial | **Planned (V1)** |
| **13. Employee Management (Non-Doctor Staff)** | Full | Full | Full | Full | N/A | N/A | **Planned (V1)** |
| **14. Granular Backend RBAC + Security Audit Logs** | Full | Full | Full | Full | Partial | Partial | **Planned (V1)** |

---

## Key Feature Decisions Derived from Matrix

1. **Core Parity with Commercial Leaders where it Matters:** DCMS delivers full clinical depth (FDI odontogram, surface conditions, treatment plans with frozen prices, prescriptions, immutable medical records) and strict financial control (invoices, partial payments, transaction-safe balances).
2. **Deliberate Scope Discipline:** Excluding US-style insurance EDI clearinghouses and 6-point perio grids prevents feature bloat during the DEPI graduation timeline while keeping the schema extensible enough to add them later.
3. **Clear Differentiation over Open-Source .NET Peers:** Most open-source ASP.NET Core clinic projects stop at CRUD for patients/appointments; DCMS adds **FDI surface charting**, **doctor schedules/time-off validation**, **concurrency-safe appointment booking**, **OWASP magic-byte file security**, and **full xUnit unit + integration test coverage**.
