# System Architecture — Dental Clinic Management System (DCMS)

> **Target Runtime:** .NET 8 LTS (`net8.0`, built with installed SDK `10.0.203`)  
> **Architecture Style:** Clean Architecture (4 core projects + test project)  
> **Database:** Microsoft SQL Server + Entity Framework Core 8.0.11

---

## 1. High-Level Architecture & Dependency Rule

Dependencies flow strictly **inward** toward `DentalClinic.Domain`. Inner layers never reference outer layers or framework persistence details.

```mermaid
flowchart TB
    Client["Frontend SPA (React or Angular - Future) / Swagger / Postman"]
    API["DentalClinic.API<br/>(Controllers, Middleware, Filters, Auth Config, DI Composition)"]
    App["DentalClinic.Application<br/>(Use-Case Services, DTOs, Validators, Interfaces, Mappings)"]
    Infra["DentalClinic.Infrastructure<br/>(EF Core DbContext, SQL Server, Identity, JWT, File Storage, Audit)"]
    Domain["DentalClinic.Domain<br/>(Entities, Value Objects, Enums, Domain Exceptions, Common)"]
    Tests["DentalClinic.Tests<br/>(Unit & Integration Tests - xUnit)"]

    Client -->|HTTPS / REST JSON| API
    API --> App
    API --> Infra
    Infra --> App
    App --> Domain
    Infra --> Domain
    Tests --> API
    Tests --> App
    Tests --> Domain
```

---

## 2. Solution Structure

```text
DentalClinic.sln
│
├── src/
│   ├── DentalClinic.Domain/
│   │   ├── Common/           # BaseEntity, AuditableEntity, ISoftDeletable, DomainException
│   │   ├── Entities/         # Patient, Doctor, Appointment, MedicalRecord, ToothCondition, Invoice, etc.
│   │   └── Enums/            # AppointmentStatus, TreatmentPlanStatus, InvoiceStatus, PaymentMethod, etc.
│   │
│   ├── DentalClinic.Application/
│   │   ├── Common/           # PagedResult<T>, Result<T>, PaginationParams, AppConstants
│   │   ├── DTOs/             # Request/Response records grouped by module
│   │   ├── Features/         # Feature-organized application services & use cases
│   │   ├── Interfaces/       # IApplicationDbContext, ITokenService, ICurrentUserService, IFileStorageService, etc.
│   │   ├── Mappings/         # Explicit static/extension mappers or Mapster configurations
│   │   ├── Services/         # Shared domain-application services (e.g., AvailabilityCalculator)
│   │   └── Validators/       # FluentValidation AbstractValidator<T> classes
│   │
│   ├── DentalClinic.Infrastructure/
│   │   ├── Identity/         # ApplicationUser, ApplicationRole, RefreshToken, TokenService, Password/User management
│   │   ├── Persistence/      # DentalClinicDbContext, EntityTypeConfigurations/, Migrations/, Interceptors/, DbSeeder
│   │   ├── Repositories/     # Specialized query/locking helpers only where EF DbContext needs augmentation
│   │   └── Services/         # LocalSecureFileStorageService, SystemDateTimeProvider, AuditLogService
│   │
│   └── DentalClinic.API/
│       ├── Controllers/      # Thin REST controllers (Auth, Patients, Doctors, Appointments, Clinical, Billing, Reports)
│       ├── Extensions/       # ServiceCollectionExtensions, SwaggerExtensions, IdentityAuthExtensions
│       ├── Filters/          # ValidationFilter / ModelState or Audit action filters
│       ├── Middleware/       # GlobalExceptionMiddleware (RFC 7807 ProblemDetails), CorrelationIdMiddleware
│       └── Program.cs        # Composition root & HTTP pipeline
│
└── tests/
    └── DentalClinic.Tests/
        ├── Unit/             # Domain state machine tests, FluentValidation tests, Application service unit tests
        └── Integration/      # WebApplicationFactory API + Auth + Concurrency + Financial integration tests
```

---

## 3. Layer Responsibilities

### 3.1 `DentalClinic.Domain`
- **Zero external NuGet dependencies** (pure C#).
- Encapsulates core business invariants inside entities (e.g., `Appointment.TransitionStatus(...)`, `Invoice.ApplyPayment(...)`, `MedicalRecord.Finalize()`).
- Defines strongly typed enums and domain exceptions (`ConflictException`, `BusinessRuleException`, `NotFoundException`, `ForbiddenAccessException`).

### 3.2 `DentalClinic.Application`
- Implements all business use cases through feature-grouped **Application Services** (e.g., `AppointmentService`, `DentalChartService`, `BillingService`).
- Exposes **DTOs (`record` types)** for every request and response; Domain entities are **never** exposed over HTTP.
- Validates incoming DTOs via **FluentValidation** before business logic executes.
- Depends only on `DentalClinic.Domain` and clean abstractions (`IApplicationDbContext`, `ICurrentUserService`, `IDateTimeProvider`, `IFileStorageService`, `IAuditService`).

### 3.3 `DentalClinic.Infrastructure`
- Implements `DentalClinicDbContext` (inheriting `IdentityDbContext<ApplicationUser, ApplicationRole, Guid>`) and `IApplicationDbContext`.
- Uses `IEntityTypeConfiguration<T>` per entity for clean Fluent API mappings, decimal precision, indexes, filtered unique indexes, and check constraints.
- Implements **ASP.NET Core Identity**, **JWT Bearer generation**, **SHA-256 hashed rotating RefreshTokens**, **EF Core Auditable interceptor**, **SQL Server appointment lock helper**, and **OWASP-compliant Secure File Storage** outside `wwwroot`.

### 3.4 `DentalClinic.API`
- Keeps controllers thin (route binding, authorization attributes, invoking application service, returning standardized `ActionResult`).
- Applies **Global Exception Handling Middleware** converting domain/validation/concurrency exceptions into RFC 7807 `ProblemDetails`.
- Configures OpenAPI/Swagger with Bearer auth, strict CORS, rate limiting on `/api/auth/*`, and health checks (`/health`).

---

## 4. Major Architectural Decisions & Rationale

| Decision | Chosen Approach | Alternatives Considered | Why This Choice Fits DCMS |
| :--- | :--- | :--- | :--- |
| **Application Orchestration** | **Feature-grouped Application Services** + `IApplicationDbContext` | Full MediatR CQRS boilerplate; Generic `IRepository<T>` + `IUnitOfWork` | Avoids ceremony and generic-repository impedance mismatch with EF Core projections/transactions while keeping use cases modular and testable. |
| **Mapping Strategy** | **Explicit extension/static mapping + Mapster (where beneficial)** | AutoMapper reflection profiles | Compile-time type safety, zero hidden runtime reflection failures, easy debugging, and clean EF `.Select(...)` query projections. |
| **Concurrency & Double-Booking** | **SQL Server `sp_getapplock` (per doctor+date) + `RowVersion` optimistic concurrency** | In-memory locks; optimistic retry only | `sp_getapplock` cleanly serializes concurrent bookings for the same doctor without locking unrelated doctors or causing range-lock deadlocks; `RowVersion` protects edits on invoices/appointments. |
| **Clinical Immutability** | **Finalization flag + append-only `MedicalRecordAddendum`** | Mutable CRUD updates | Matches real medical-legal standards; prevents silent alteration of historical diagnoses/notes. |
| **Multi-Branch Readiness** | **Single-clinic default + `ClinicSettings` entity + clean FK boundaries** | Full multi-tenant `TenantId` query filters everywhere | Meets single-clinic scope with zero SaaS overhead while keeping an easy upgrade path (`BranchId`) if the clinic expands. |
| **API Error Contract** | **RFC 7807 `ProblemDetails`** | Ad-hoc `{ success, error }` wrappers | Industry standard for ASP.NET Core; cleanly carries validation errors (`400`/`422`), conflicts (`409`), and trace IDs. |

---

## 5. Cross-Cutting Concerns

1. **Structured Logging:** `ILogger` / `Serilog` with request correlation IDs and strict PII redaction (never log patient diagnoses, national IDs, passwords, or tokens).
2. **Audit Logging (`AuditLog`):** Explicit security & domain audit events (Logins, Failed Logins, User Role/Status Changes, Medical Record Finalization, Invoice Creation/Voiding, Payment Posting, Attachment Deletion).
3. **Configuration & Secrets:** Connection strings and `Jwt:Key` stored via `dotnet user-secrets` in development and environment variables / Key Vault in production; startup fails fast if `Jwt:Key` is missing or `< 32` chars.
