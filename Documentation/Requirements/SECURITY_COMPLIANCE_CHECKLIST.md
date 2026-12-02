# Security & Compliance Checklist — DCMS

| Area | Control Implemented | Verification / Code Location |
| :--- | :--- | :--- |
| **Secret Management** | `Jwt:Key` (min 32 chars) and `SeedAdmin` credentials are never hardcoded in `appsettings.json`; startup fails fast if `Jwt:Key` is missing. | `DentalClinic.Infrastructure/DependencyInjection.cs` |
| **Password Hashing & Lockout** | ASP.NET Core Identity PBKDF2 hashing; min 8 chars + upper/lower/digit; 5-attempt lockout for 15 minutes. | `DentalClinic.Infrastructure/DependencyInjection.cs` |
| **Token Rotation & Theft Detection** | Access tokens expire in 20 minutes; refresh tokens are stored as SHA-256 hashes and rotated on use; presenting a revoked token revokes the entire token family. | `TokenService.cs`, `IdentityAuthService.cs` (`IdentityAndSeedingIntegrationTests`) |
| **Backend RBAC** | Every controller (except `AuthController` login/refresh) enforces `[Authorize]` and explicit role policies (`CleanArchitectureTests` verifies no controller misses `[Authorize]`). | `API/Controllers/*`, `CleanArchitectureTests.cs` |
| **Clinical Privacy** | `Receptionist` & `Accountant` receive `403` on `/api/medical-records` & `/api/dental-chart`; `Accountant` patient DTOs redact `Allergies` & `ChronicConditions`. | `PatientService.cs`, `ClinicWorkflowIntegrationTests` |
| **Clinical & Financial Immutability** | Finalized `MedicalRecord`s reject edits (`409`); `Payment`s cannot be edited/deleted; `Invoice` voids blocked once payments exist. | `MedicalRecord.cs`, `Invoice.cs` (`DomainRulesTests`) |
| **OWASP File Uploads** | Extension allow-list (`.jpg`, `.jpeg`, `.png`, `.webp`, `.pdf`), binary magic-byte header validation, `10 MB` cap, GUID filenames stored outside `wwwroot`, `nosniff` download header. | `LocalSecureFileStorageService.cs` (`FileStorageSecurityTests`) |
| **Rate Limiting & Error Hygiene** | Fixed-window rate limiter (`20 req/min`) on auth endpoints; `GlobalExceptionMiddleware` returns RFC 7807 `application/problem+json` and hides internal exceptions in Production. | `Program.cs`, `GlobalExceptionMiddleware.cs` (`ApiPipelineAndAuthTests`) |
| **Audit Trail** | `AuditLog` records logins, failed logins, token reuse events, user activation changes, medical record finalizations, invoices, payments, and attachment actions. | `AuditService.cs`, `ReportsController.cs` |
