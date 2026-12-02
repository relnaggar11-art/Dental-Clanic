# REST API Specification — Dental Clinic Management System (DCMS)

> **Base Path:** `/api`  
> **Format:** JSON (`application/json`, `multipart/form-data` for file uploads)  
> **Authentication:** `Authorization: Bearer <jwt_access_token>`

---

## 1. API Conventions & Standard Envelopes

### 1.1 Pagination Envelope (`PagedResponse<T>`)
Used by all paginated `GET` collection endpoints (`?pageNumber=1&pageSize=20&sortBy=...&sortDir=asc|desc`):
```json
{
  "items": [],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 142,
  "totalPages": 8,
  "hasPreviousPage": false,
  "hasNextPage": true
}
```

### 1.2 Standard Error Response (RFC 7807 `ProblemDetails`)
```json
{
  "type": "https://httpstatuses.com/409",
  "title": "Appointment Scheduling Conflict",
  "status": 409,
  "detail": "Doctor already has an appointment from 10:00 to 10:30.",
  "instance": "/api/appointments",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00",
  "errors": {}
}
```
- `200 OK`: Successful read or update returning payload.
- `201 Created`: Resource created (with `Location` header).
- `204 No Content`: Successful action/delete with no body.
- `400 Bad Request` / `422 Unprocessable Entity`: Validation or domain rule failure.
- `401 Unauthorized`: Missing, expired, or invalid JWT / refresh token.
- `403 Forbidden`: Authenticated user lacks required role or resource permission.
- `404 Not Found`: Resource does not exist (or route constraint mismatch).
- `409 Conflict`: Appointment overlap, concurrency (`RowVersion`) conflict, finalized record edit attempt, or duplicate unique key.

---

## 2. Authentication & User Management Endpoints

### 2.1 `POST /api/auth/login`
- **Role:** Public (`[AllowAnonymous]`)
- **Request DTO (`LoginRequestDto`):** `{ emailOrUserName, password }`
- **Validation:** Required non-empty credentials.
- **Business Logic:** Validates credentials via `UserManager` + `SignInManager` (enforces `IsActive == true` and lockout policy), generates JWT access token + rotating `RefreshToken` (stored hashed), logs audit event.
- **Response (`200 OK`, `AuthResponseDto`):** `{ accessToken, expiresAtUtc, refreshToken, user: { id, fullName, email, role, doctorId } }`
- **Errors:** `401 Unauthorized` (invalid credentials or inactive account), `423 Locked` (too many failed attempts).

### 2.2 `POST /api/auth/refresh-token`
- **Role:** Public (`[AllowAnonymous]`)
- **Request DTO (`RefreshTokenRequestDto`):** `{ refreshToken }`
- **Business Logic:** Hashes token, looks up active `RefreshToken`, checks expiration & revocation; if already revoked (possible token theft), revokes token family; otherwise rotates to a new `RefreshToken` and issues a fresh JWT.
- **Response (`200 OK`):** `AuthResponseDto`
- **Errors:** `401 Unauthorized`

### 2.3 `POST /api/auth/logout`
- **Role:** Authenticated (`[Authorize]`)
- **Request DTO (`LogoutRequestDto`):** `{ refreshToken }`
- **Business Logic:** Revokes the submitted refresh token owned by the current user and logs audit entry.
- **Response:** `204 No Content`

### 2.4 `POST /api/auth/change-password`
- **Role:** Authenticated (`[Authorize]`)
- **Request DTO:** `{ currentPassword, newPassword }`
- **Response:** `204 No Content` | **Errors:** `400 Bad Request`

### 2.5 Admin User & Employee Endpoints (`/api/users`, `/api/employees`)
- `GET /api/users` (`Admin`): Paginated user list with role & status filters.
- `POST /api/users` (`Admin`): Create staff user + role assignment (`Admin`, `Receptionist`, `Doctor`, `Accountant`).
- `PATCH /api/users/{id}/status` (`Admin`): Activate/deactivate account (`BR-SEC-01` prevents self-lockout of last admin).
- `POST /api/users/{id}/reset-password` (`Admin`): Admin password reset.
- `GET /api/employees`, `POST /api/employees`, `PUT /api/employees/{id}` (`Admin`): Manage non-doctor staff profiles (`JobTitle`, `Department`, `HireDate`, `Salary`, `Phone`).

---

## 3. Patient Management & Attachments Endpoints

| Method | Endpoint | Roles | Purpose & Validation / Logic |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/patients` | `Admin`, `Receptionist`, `Doctor`, `Accountant` | Paginated search by `search` (name/phone/code), `gender`, `isActive`. (`Accountant` receives minimal billing-safe fields.) |
| `GET` | `/api/patients/{id}` | `Admin`, `Receptionist`, `Doctor`, `Accountant` | Aggregated patient overview; medical alerts/clinical summaries filtered out for `Accountant`. `404` if not found. |
| `POST` | `/api/patients` | `Admin`, `Receptionist`, `Doctor` | `CreatePatientDto` (`fullName`, `phone`, `dateOfBirth`, `gender`, `nationalId`, `address`, `emergencyContact*`, `allergies`, `chronicConditions`). Generates unique `PatientCode` (e.g., `PAT-000123`). Checks unique phone/nationalId if configured. Returns `201`. |
| `PUT` | `/api/patients/{id}` | `Admin`, `Receptionist`, `Doctor` | Updates demographics; only `Doctor`/`Admin` may modify clinical medical alert fields (`allergies`, `chronicConditions`). |
| `DELETE` | `/api/patients/{id}` | `Admin` | Soft-delete (`204 No Content`). Blocked (`409`) if patient has active upcoming appointments or unpaid invoices. |
| `GET` | `/api/patients/{id}/attachments` | `Admin`, `Doctor` | Lists X-rays and clinical documents metadata. |
| `POST` | `/api/patients/{id}/attachments` | `Admin`, `Doctor` | `multipart/form-data` (`file`, `category`: `XRay|LabReport|Consent|Other`, `notes`, optional `medicalRecordId`). Validates extension, `<= 10 MB`, magic bytes (`BR-SEC-02`). Returns `201`. |
| `GET` | `/api/patients/{id}/attachments/{attachmentId}/download` | `Admin`, `Doctor` | Streams file from secure directory outside `wwwroot` with `X-Content-Type-Options: nosniff`. |
| `DELETE` | `/api/patients/{id}/attachments/{attachmentId}` | `Admin`, `Doctor` | Soft-deletes metadata & writes `AuditLog`. |
| `GET` | `/api/patients/{id}/timeline` | `Admin`, `Receptionist`, `Doctor`, `Accountant` | Role-filtered chronological patient timeline (appointments, medical records, odontogram, prescriptions, invoices, payments). |

---

## 4. Doctor Management & Availability Endpoints

| Method | Endpoint | Roles | Purpose & Validation / Logic |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/doctors` | Authenticated | Paginated doctor directory (`specialization`, `isActive`). |
| `GET` | `/api/doctors/{id}` | Authenticated | Doctor profile, specialization, consultation fee, and weekly schedules. |
| `POST` | `/api/doctors` | `Admin` | Creates `Doctor` linked 1-to-1 with an `ApplicationUser` (or creates both atomically). Validates unique `LicenseNumber`. Returns `201`. |
| `PUT` | `/api/doctors/{id}` | `Admin` | Updates specialization, license, consultation fee, active status. |
| `PUT` | `/api/doctors/{id}/schedules` | `Admin` | Replaces/updates weekly `DoctorSchedule` slots; validates `StartTime < EndTime` and no overlapping blocks on the same `DayOfWeek`. |
| `POST` | `/api/doctors/{id}/time-off` | `Admin`, `Doctor` (own) | Adds `DoctorTimeOff` block (`startDateTime`, `endDateTime`, `reason`); warns/rejects (`409`) if conflicting active appointments exist. |
| `GET` | `/api/doctors/{id}/availability` | Authenticated | Query `?date=YYYY-MM-DD&durationMinutes=30`. Computes free start/end slots from `DoctorSchedule` minus `DoctorTimeOff` and active `Appointment`s. |

---

## 5. Appointment Management Endpoints

| Method | Endpoint | Roles | Purpose & Validation / Logic |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/appointments` | `Admin`, `Receptionist`, `Doctor` | Filter by `fromDate`, `toDate`, `doctorId`, `patientId`, `status`. `Doctor` defaults/restricts to own appointments unless `Admin`/`Receptionist`. |
| `GET` | `/api/appointments/{id}` | `Admin`, `Receptionist`, `Doctor` | Single appointment detail with `RowVersion`. |
| `POST` | `/api/appointments` | `Admin`, `Receptionist` | `CreateAppointmentDto` (`patientId`, `doctorId`, `startTimeUtc`, `durationMinutes`, `reason`, `notes`). Runs under doctor-date `sp_getapplock` validating `BR-APT-01`..`06`. Returns `201`. |
| `PUT` | `/api/appointments/{id}` | `Admin`, `Receptionist` | Reschedules/updates appointment (`rowVersion` required). Re-runs working hours, time-off, and overlap checks. `409` on conflict/concurrency mismatch. |
| `PATCH` | `/api/appointments/{id}/status` | `Admin`, `Receptionist`, `Doctor` | `UpdateAppointmentStatusDto` (`status`, `cancellationReason`, `rowVersion`). Enforces `BR-APT-05` state machine (`Doctor` allowed `CheckedIn → Completed`). |
| `DELETE` | `/api/appointments/{id}` | `Admin`, `Receptionist` | Cancels/soft-deletes scheduled appointment (`409` if already `Completed`). |
| `GET` | `/api/appointments/upcoming-reminders` | `Admin`, `Receptionist` | `?hoursAhead=24`. Lists upcoming `Scheduled`/`Confirmed` appointments with patient phone and pre-formatted reminder text. |

---

## 6. Medical Records & Dental Chart (Odontogram) Endpoints

### 6.1 Medical Records
| Method | Endpoint | Roles | Purpose & Validation / Logic |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/medical-records` | `Admin`, `Doctor` | Paginated clinical records filtered by `patientId`, `doctorId`, `from`, `to`. (`403` for `Receptionist` & `Accountant`). |
| `GET` | `/api/patients/{id}/medical-records` | `Admin`, `Doctor` | Full chronological clinical timeline for patient `{id}`, including diagnoses and addenda. |
| `POST` | `/api/medical-records` | `Doctor` | `CreateMedicalRecordDto` (`patientId`, `appointmentId?`, `chiefComplaint`, `examinationFindings`, `clinicalNotes`, `diagnoses[]`, `finalizeNow`). `DoctorId` resolved from JWT claim. Returns `201`. |
| `PUT` | `/api/medical-records/{id}` | `Doctor` (author) | Updates draft (`IsFinalized == false`) record. Returns `409` if already finalized (`BR-CLN-01`). |
| `POST` | `/api/medical-records/{id}/finalize` | `Doctor` (author) | Locks record (`IsFinalized = true`, timestamps `FinalizedAtUtc`) and writes `AuditLog`. |
| `POST` | `/api/medical-records/{id}/addenda` | `Doctor`, `Admin` | Appends immutable `MedicalRecordAddendum` (`note`) to a finalized record. |

### 6.2 Dental Chart (Odontogram)
| Method | Endpoint | Roles | Purpose & Validation / Logic |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/dental-chart/catalog` | Authenticated | Returns static FDI `ToothCatalog` (`11–48`, `51–85`) and `SurfaceCatalog` (`M, D, O, I, B, L, P, F`). |
| `GET` | `/api/patients/{id}/dental-chart` | `Admin`, `Doctor` | Returns all 32 permanent + 20 primary teeth with current `PatientToothStatus` and grouped `ToothCondition`s (active & historical). |
| `PUT` | `/api/patients/{id}/dental-chart/teeth/{fdiCode}/status` | `Doctor` | Updates tooth structural status (`Present`, `Missing`, `Extracted`, `Impacted`, `Implant`, `Crown`, `RootCanalTreated`) and logs history. |
| `POST` | `/api/patients/{id}/dental-chart/conditions` | `Doctor` | Records surface/whole-tooth condition (`fdiToothCode`, `surfaceCode?`, `conditionType`, `status`: `Existing|Planned|Completed`, `material?`, `medicalRecordId?`, `notes`). Validates `BR-CLN-02` & `BR-CLN-03`. |
| `GET` | `/api/patients/{id}/dental-chart/teeth/{fdiCode}/history` | `Admin`, `Doctor` | Chronological change log for a specific tooth. |

---

## 7. Procedures, Treatment Plans & Prescriptions Endpoints

| Method | Endpoint | Roles | Purpose & Validation / Logic |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/procedures` | Authenticated | Searchable catalog of clinic procedures (`code`, `name`, `category`, `defaultPrice`, `requiresTooth`). |
| `POST` / `PUT` | `/api/procedures` | `Admin` | Manage procedure catalog. |
| `GET` | `/api/treatment-plans` | `Admin`, `Doctor`, `Receptionist`, `Accountant` | Filter by `patientId`, `doctorId`, `status`. |
| `GET` | `/api/treatment-plans/{id}` | `Admin`, `Doctor`, `Receptionist`, `Accountant` | Full plan with itemized `TreatmentItem`s, tooth codes, frozen `UnitPrice`s, and `CompletionPercentage`. |
| `POST` | `/api/treatment-plans` | `Doctor` | Creates `TreatmentPlan` + `TreatmentItem`s; snapshots `Procedure.DefaultPrice` at creation (`BR-TRT-01`) and validates `BR-TRT-02`. Returns `201`. |
| `PUT` | `/api/treatment-plans/{id}` | `Doctor` | Updates draft/proposed plan or adds items (`409` if `Completed`/`Cancelled`). |
| `PATCH` | `/api/treatment-plans/{id}/items/{itemId}/status` | `Doctor` | Updates item status (`Pending`, `Scheduled`, `InProgress`, `Completed`, `Cancelled`); optionally updates linked odontogram `Planned → Completed`. |
| `GET` | `/api/patients/{id}/prescriptions` | `Admin`, `Doctor` | Patient prescription history. |
| `POST` | `/api/prescriptions` | `Doctor` | Creates immutable `Prescription` + `PrescriptionItem[]` (`medicationName`, `dosage`, `frequency`, `duration`, `instructions`). |

---

## 8. Billing, Invoices & Payments Endpoints

| Method | Endpoint | Roles | Purpose & Validation / Logic |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/invoices` | `Admin`, `Accountant` | Paginated invoices filtered by `patientId`, `status`, `fromDate`, `toDate`, `hasOutstandingBalance`. |
| `GET` | `/api/invoices/{id}` | `Admin`, `Accountant`, `Receptionist` (balance summary) | Full invoice with `InvoiceItem`s, `Payment`s, `TotalAmount`, `PaidAmount`, `OutstandingBalance`. |
| `GET` | `/api/invoices/{id}/print` | `Admin`, `Accountant`, `Receptionist` | Formatted printable invoice payload (clinic details, itemized procedures/teeth, payment ledger). |
| `POST` | `/api/invoices` | `Admin`, `Accountant` | Creates invoice from `TreatmentPlan`/`TreatmentItem`s or standalone `Procedure`s. Server computes all totals (`BR-FIN-01`), prevents double-billing (`BR-FIN-04`). Returns `201`. |
| `POST` | `/api/invoices/{id}/issue` | `Admin`, `Accountant` | Transitions `Draft → Issued`. |
| `POST` | `/api/invoices/{id}/void` | `Admin`, `Accountant` | Voids unpaid (`PaidAmount == 0`) invoice with `voidReason` + `AuditLog`. |
| `GET` | `/api/payments` | `Admin`, `Accountant` | Paginated payments filtered by `invoiceId`, `patientId`, `paymentMethod`, `fromDate`, `toDate`. |
| `POST` | `/api/payments` | `Admin`, `Accountant` | `CreatePaymentDto` (`invoiceId`, `amount`, `paymentMethod`, `referenceNumber?`, `notes?`). Transactional balance check (`BR-FIN-02`), updates invoice status (`BR-FIN-03`), logs `AuditLog`. Returns `201`. |

---

## 9. Dashboard, Reports & Audit Endpoints

| Method | Endpoint | Roles | Purpose & Response Summary |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/reports/dashboard` | Authenticated (role-scoped) | `Admin`: full clinic KPIs (total/new patients, today's appointment status breakdown, monthly revenue, collected vs. outstanding). `Doctor`: own appointments & patients today. `Receptionist`: today's queue counts. `Accountant`: financial KPIs. |
| `GET` | `/api/reports/revenue` | `Admin`, `Accountant` | `?granularity=monthly|yearly&from=...&to=...`. Returns time-series billed amount, collected amount, payment method breakdown, and outstanding receivables for charts. |
| `GET` | `/api/reports/doctors` | `Admin`, `Doctor` (own only) | `?from=...&to=...`. Returns per-doctor completed/cancelled/no-show counts, procedures performed, and billed/collected revenue. |
| `GET` | `/api/audit-logs` | `Admin` | Paginated security and domain audit trail filtered by `userId`, `entityName`, `action`, `fromUtc`, `toUtc`. |

---

## 10. Dental Supply Inventory Endpoints

| Method | Endpoint | Roles | Purpose & Validation / Logic |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/inventory` | `Admin`, `Doctor` | Paginated dental supplies filtered by `search`, `category`, `lowStockOnly`. |
| `GET` | `/api/inventory/low-stock` | `Admin`, `Doctor` | Lists active items where `QuantityOnHand <= ReorderLevel`. |
| `GET` | `/api/inventory/{id}/transactions` | `Admin`, `Doctor` | Stock ledger history (`StockIn`, `StockOut`, `Adjustment`). |
| `POST` | `/api/inventory` | `Admin` | Registers a new supply SKU with optional initial stock and reorder threshold. |
| `POST` | `/api/inventory/{id}/adjust` | `Admin`, `Doctor` | Records stock intake/consumption/adjustment; rejects reductions below `0` (`422`). |
