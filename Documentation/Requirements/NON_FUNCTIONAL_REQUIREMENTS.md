# Non-Functional Requirements — Dental Clinic Management System (DCMS)

---

## 1. Performance & Scalability
- **NFR-01 (API Latency):** Standard paginated list and detail endpoints (`GET /api/patients`, `GET /api/appointments`, `GET /api/patients/{id}/dental-chart`) shall respond in `< 300 ms` at p95 under normal single-clinic load (up to 50,000 patients / 200,000 appointments).
- **NFR-02 (Server-Side Pagination):** All collection endpoints must enforce pagination (`pageNumber`, `pageSize` with a max cap such as `100`) and use `.AsNoTracking()` + projection DTOs on read queries.
- **NFR-03 (Database Indexing):** Foreign keys, patient search columns (phone, national ID, name), appointment lookup composites (`DoctorId, StartTimeUtc`), and invoice/audit date indexes must be explicitly configured in EF Core.
- **NFR-04 (Async & Cancellation):** All I/O-bound controller and service operations shall use `async/await` and propagate `CancellationToken`.

---

## 2. Security & Data Privacy
- **NFR-05 (Authentication):** Short-lived JWT Bearer tokens (e.g., 15–30 minutes) signed with HMAC-SHA256 (`>= 256-bit` key loaded from User Secrets / Environment Variables—never committed to source control) paired with hashed, single-use rotating refresh tokens stored in SQL Server.
- **NFR-06 (Backend Authorization):** Every protected endpoint must enforce `[Authorize]` and role/policy checks at the API & Application layers; frontend guards are strictly UI convenience.
- **NFR-07 (Password Security):** Minimum 8 characters, mixed case and digit requirements via ASP.NET Core Identity, account lockout on repeated failed logins (`MaxFailedAccessAttempts = 5`).
- **NFR-08 (Sensitive Data Hygiene):** Never log JWTs, passwords, refresh tokens, or full patient clinical notes/PII in structured logs (`Serilog` / `ILogger`).
- **NFR-09 (File Upload Hardening):** Enforce extension allow-listing, binary magic-byte header validation, max size limit (`10 MB`), server-generated random filenames, and storage outside `wwwroot`.
- **NFR-10 (Transport & Headers):** Enforce HTTPS redirection and HSTS in production, strict CORS origin allow-listing, and `X-Content-Type-Options: nosniff` on file downloads.

---

## 3. Reliability, Integrity & Maintainability
- **NFR-11 (ACID Transactions):** Appointment booking overlap checks, invoice payment posting, and treatment-item completion + odontogram updates must execute inside explicit database transactions.
- **NFR-12 (Concurrency Safety):** Optimistic concurrency (`RowVersion`) on `Appointment`, `MedicalRecord`, `TreatmentPlan`, and `Invoice`; serialized doctor-slot locking on appointment creation/rescheduling.
- **NFR-13 (Clinical & Financial Retention):** Use soft-delete (`IsDeleted`, `DeletedAtUtc`) where deletion is permitted, and forbid physical deletion of finalized medical records, issued invoices, and posted payments.
- **NFR-14 (Standardized Error Handling):** Global exception middleware returning RFC 7807 `ProblemDetails` (`application/problem+json`) with consistent HTTP status codes (`400`, `401`, `403`, `404`, `409`, `422`, `500`) and correlation/trace IDs without leaking stack traces in production.
- **NFR-15 (Testability & Coverage):** Clean Architecture dependency isolation verified with xUnit unit tests (domain rules, validators, services) and integration tests (`WebApplicationFactory` + SQL Server / Testcontainers / isolated test DB).
- **NFR-16 (API Documentation):** Complete OpenAPI / Swagger UI documentation with JWT Bearer security scheme, XML/summary descriptions, and example response codes.
