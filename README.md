# Dental Clinic Management System (DCMS) — Backend API

A Clean Architecture **ASP.NET Core (.NET 8 LTS)** REST API with **Entity Framework Core**, **Microsoft SQL Server**, **ASP.NET Core Identity**, **JWT + Rotating Refresh Tokens**, **FluentValidation**, **FDI (ISO 3950) Dental Charting**, and **xUnit** automated testing.

---

## 1. Solution Structure

```text
DentalClinic/
├── client/                           # React 18 + TypeScript + Vite SPA (FDI Odontogram, Scheduler, Billing)
├── src/
│   ├── DentalClinic.Domain/          # Entities, Enums, Domain Exceptions (0 dependencies)
│   ├── DentalClinic.Application/     # Use-Case Services, DTOs, Validators, Interfaces
│   ├── DentalClinic.Infrastructure/  # EF Core DbContext, SQL Server, Identity, JWT, Secure File Storage
│   └── DentalClinic.API/             # REST Controllers, ProblemDetails Middleware, Swagger, Rate Limiting
├── tests/
│   └── DentalClinic.Tests/           # xUnit Unit & Integration Tests
├── Dockerfile
├── docker-compose.yml
├── DentalClinic.http
└── DentalClinic.postman_collection.json
```

---

## 2. Prerequisites

- **.NET 8 Runtime / .NET 8–10 SDK** (verified with `.NET SDK 10.0.203` + `net8.0` target)
- **Microsoft SQL Server** (LocalDB, SQL Server Express `.\SQLEXPRESS`, or Docker SQL Server 2022)
- **`dotnet-ef`** (`dotnet tool install -g dotnet-ef`)

---

## 3. Secure Configuration (User Secrets)

Never commit `Jwt:Key` or initial admin credentials to `appsettings.json`. Set them via User Secrets inside `src/DentalClinic.API`:

```powershell
cd src/DentalClinic.API
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "REPLACE_WITH_A_RANDOM_64_CHARACTER_SECRET_KEY_FOR_DEVELOPMENT_ONLY"
dotnet user-secrets set "SeedAdmin:Email" "admin@dentalclinic.local"
dotnet user-secrets set "SeedAdmin:UserName" "admin"
dotnet user-secrets set "SeedAdmin:Password" "Admin@123456"
```

---

## 4. Database Setup & Migrations

Update `ConnectionStrings:DefaultConnection` in `appsettings.json` (or User Secrets) if using SQL Server Express or Docker, then apply migrations:

```powershell
dotnet ef database update --project src/DentalClinic.Infrastructure --startup-project src/DentalClinic.API
```

On startup, `DbSeeder` automatically:
1. Applies pending EF Core migrations (on relational SQL Server).
2. Seeds RBAC roles (`Admin`, `Receptionist`, `Doctor`, `Accountant`).
3. Seeds all 52 ISO 3950 / FDI teeth (`11–48` permanent, `51–85` primary) and 8 tooth surfaces (`M, D, O, I, B, L, P, F`).
4. Seeds default `ClinicSettings` and starter dental `Procedure` catalog.
5. Seeds the initial `Admin` user if `SeedAdmin:Email` and `SeedAdmin:Password` are configured.

---

## 5. Build, Test & Run

```powershell
# Build solution
dotnet build DentalClinic.slnx

# Run all xUnit unit and integration tests
dotnet test tests/DentalClinic.Tests/DentalClinic.Tests.csproj

# Run API (Swagger UI available at /swagger in Development)
dotnet run --project src/DentalClinic.API
```

---

## 6. Frontend (React + TypeScript) & Docker Deployment

### Local Frontend Development (requires Node.js 20+)
```bash
cd client
npm install
npm run dev
```
The Vite dev server runs on `http://localhost:5173` and proxies `/api` requests to `http://localhost:5000`.

### Full-Stack Docker Deployment (SQL Server + API + Nginx Client)
```bash
# Set strong MSSQL_SA_PASSWORD and JWT_SIGNING_KEY in .env before running
docker compose up --build -d
```
- Frontend UI: `http://localhost:3000`
- Backend API: `http://localhost:8080` (`/health`)
