# Business Rules Specification — DCMS

> Every rule below (`BR-*`) will be enforced in the `Domain` / `Application` layers, backed by database constraints where applicable, and covered by unit & integration tests.

---

## 1. Appointment & Scheduling Rules (`BR-APT`)

| Rule ID | Business Rule | Enforcement Layer |
| :--- | :--- | :--- |
| **BR-APT-01** | **Valid Working Hours:** An appointment's start and end times must fall completely within an active `DoctorSchedule` block for the assigned doctor on that day of week. | Application Service + Domain |
| **BR-APT-02** | **Time-Off Exclusion:** An appointment cannot overlap any approved `DoctorTimeOff` period for the assigned doctor. | Application Service |
| **BR-APT-03** | **No Double-Booking (Overlap Check):** For the same `DoctorId`, no two appointments with active statuses (`Scheduled`, `Confirmed`, `CheckedIn`, `Completed`) may overlap: `NewStart < ExistingEnd && NewEnd > ExistingStart`. (`Cancelled` and `NoShow` release the slot.) | Application + DB Transaction Lock |
| **BR-APT-04** | **Valid Duration & Future Booking:** `DurationMinutes` must be between `10` and `240` minutes (and a multiple of `5` or `15` per `ClinicSettings`). New appointments cannot be booked in the past (with configurable small grace window, e.g., 5 mins). | FluentValidation + Domain |
| **BR-APT-05** | **Valid Status State Machine:** Transitions are strictly enforced:<br>• `Scheduled` → `Confirmed`, `CheckedIn`, `Cancelled`, `NoShow`<br>• `Confirmed` → `CheckedIn`, `Cancelled`, `NoShow`<br>• `CheckedIn` → `Completed`, `Cancelled`, `NoShow`<br>• `Completed`, `Cancelled`, `NoShow` are terminal states. | Domain Entity Method |
| **BR-APT-06** | **Inactive Doctor/Patient Guard:** Appointments cannot be created for deactivated doctors or soft-deleted/inactive patients. | Application Service |

---

## 2. Clinical Records & Odontogram Rules (`BR-CLN`)

| Rule ID | Business Rule | Enforcement Layer |
| :--- | :--- | :--- |
| **BR-CLN-01** | **Clinical Record Immutability:** Once `MedicalRecord.IsFinalized == true`, its core clinical fields (`ChiefComplaint`, `ClinicalNotes`, `ExaminationFindings`, `Diagnoses`) cannot be modified or deleted. Corrections require creating a `MedicalRecordAddendum`. | Domain + Application |
| **BR-CLN-02** | **Valid FDI Tooth & Surface Codes:** Any tooth reference must exist in `ToothCatalog` (Permanent `11–48` or Primary `51–85`), and any surface code must exist in `SurfaceCatalog` (`M, D, O, I, B, L, P, F`). | FluentValidation + DB FK |
| **BR-CLN-03** | **Surface Applicability Check:** Anterior teeth (`IsAnterior == true`: incisors/canines `x1–x3`) use `I` (Incisal) instead of `O` (Occlusal); posterior teeth (`x4–x8`) use `O` instead of `I`. | Application Validation |
| **BR-CLN-04** | **Odontogram History Preservation:** Updating a tooth's status or surface condition appends a timestamped `ToothCondition` history event rather than erasing prior history. | Application Service |
| **BR-CLN-05** | **Appointment Linkage Validation:** If `MedicalRecord` or `Prescription` specifies an `AppointmentId`, that appointment must belong to the same `PatientId` and `DoctorId`. | Application Service |

---

## 3. Treatment Plans & Prescriptions Rules (`BR-TRT`)

| Rule ID | Business Rule | Enforcement Layer |
| :--- | :--- | :--- |
| **BR-TRT-01** | **Price Snapshotting:** When a `TreatmentItem` is added, `UnitPrice` is copied from `Procedure.DefaultPrice` (or explicitly overridden by authorized `Doctor`/`Admin` if allowed) and stored permanently on `TreatmentItem`. Later updates to `Procedure.DefaultPrice` do not mutate existing `TreatmentItem`s. | Application Service |
| **BR-TRT-02** | **Tooth Requirement Validation:** If `Procedure.RequiresTooth == true`, then `TreatmentItem.FdiToothCode` must be provided. | Application Validation |
| **BR-TRT-03** | **Plan Auto-Progress & Completion:** A `TreatmentPlan` cannot be marked `Completed` while it still contains `TreatmentItem`s in `Pending`, `Scheduled`, or `InProgress` states (all items must be `Completed` or `Cancelled`). | Domain Method |
| **BR-TRT-04** | **Prescription Integrity:** A `Prescription` must contain at least one `PrescriptionItem` with non-empty medication name, dosage, frequency, and duration, and becomes read-only upon issuance. | FluentValidation + Domain |

---

## 4. Billing, Invoices & Payments Rules (`BR-FIN`)

| Rule ID | Business Rule | Enforcement Layer |
| :--- | :--- | :--- |
| **BR-FIN-01** | **Server-Side Totals Only:** `Invoice.Subtotal`, `DiscountAmount`, `TaxAmount`, `TotalAmount`, `PaidAmount`, and `OutstandingBalance` are computed exclusively on the server using `decimal(18,2)` with `MidpointRounding.AwayFromZero`. | Domain + Application |
| **BR-FIN-02** | **Overpayment Prevention:** A `Payment` is rejected if `Payment.Amount <= 0` or `Payment.Amount > Invoice.OutstandingBalance`. | Domain + DB Transaction |
| **BR-FIN-03** | **Invoice State Transitions:**<br>• `Draft` → `Issued` or `Voided`<br>• `Issued` → `PartiallyPaid` (when `0 < PaidAmount < TotalAmount`), `Paid` (when `PaidAmount == TotalAmount`), or `Voided` (only if `PaidAmount == 0`)<br>• `PartiallyPaid` → `Paid` (cannot be voided once payments exist; refunds/adjustments must be explicit credit/adjustment entries if needed)<br>• `Paid` and `Voided` are terminal. | Domain Entity Method |
| **BR-FIN-04** | **Duplicate Treatment Item Billing Guard:** A `TreatmentItem` already billed on a non-voided `InvoiceItem` cannot be billed a second time on another invoice. | Application + Filtered Unique Index |
| **BR-FIN-05** | **Financial Immutability:** Posted `Payment` records cannot be updated or deleted; corrections require audit-logged reversal/adjustment workflows. | Application + DB Permissions |

---

## 5. Security & File Upload Rules (`BR-SEC`)

| Rule ID | Business Rule | Enforcement Layer |
| :--- | :--- | :--- |
| **BR-SEC-01** | **Staff Self-Deactivation Guard:** An `Admin` cannot deactivate or remove their own `Admin` role if they are the last active `Admin` in the system. | Application Service |
| **BR-SEC-02** | **Magic-Byte File Validation:** Uploaded attachments/X-rays must pass extension allow-list (`.jpg`, `.jpeg`, `.png`, `.webp`, `.pdf`), size cap (`<= 10 MB`), and binary header signature check before being persisted outside `wwwroot`. | Infrastructure File Service |
