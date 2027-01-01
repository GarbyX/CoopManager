# CoopManager — Full-Stack Cooperative Society Manager (.NET 10)

A full-stack **Cooperative Society Management** web application built end-to-end in **C#** using **.NET 10**, **ASP.NET Core Web API**, **Blazor**, **Entity Framework Core**, and **PostgreSQL**.

Designed to streamline cooperative member onboarding, credential security, monthly dues collection and treasurer compliance reporting with strong financial ledger integrity.

---

## Key Features

- **Dynamic Member Sign-Up & Onboarding:** Self-service registration creates a member profile, generates a sequential membership number (`COOP-YYYY-XXXX`), hashes passwords securely, and initializes the member's active monthly dues obligation inside a single database transaction.
- **JWT Authentication & Forced Password Rotation:** Custom Blazor `AuthenticationStateProvider` and `DelegatingHandler` attach Bearer tokens automatically across API calls, enforcing `MustChangePassword` redirects and password non-reuse validation.
- **Monthly Dues & Payment Ledger:** Members view pending, partially paid, overdue, and settled billing cycles, submit full or partial payments, and receive immutable receipt references (`COOP-YYYYMM-XXXXXX`).
- **Concurrency & Financial Precision:** Uses `decimal(18,2)` for all monetary fields, `DeleteBehavior.Restrict` to protect historical audit trails, and PostgreSQL `xmin` optimistic concurrency tokens to prevent race conditions during payment settlement.
- **Treasurer Collection Dashboard:** Role-protected (`Treasurer` / `Admin`) overview aggregating expected vs. collected totals, collection percentages, billing cycle breakdowns, and real-time member filtering.

---

## Tech Stack

| Layer | Technology |
| :--- | :--- |
| **Frontend** | ASP.NET Core Blazor (`InteractiveAuto` / Razor Components, Tailwind CSS) |
| **Backend API** | ASP.NET Core Minimal APIs (.NET 10), JWT Bearer Authentication, RBAC |
| **Shared Contracts** | C# Class Library (`DataAnnotations` validation models & immutable DTO records) |
| **Database & ORM** | PostgreSQL 17, Entity Framework Core, Npgsql |
| **DevOps & Local Setup** | Docker, Docker Compose, Environment-based configuration |

---

## Project Structure

```text
coop-society-manager/
├── .env.example
├── .gitignore
├── docker-compose.yml
├── README.md
├── CoopManager.sln
├── CoopManager.Shared/
│   ├── CoopManager.Shared.csproj
│   └── Contracts/
│       ├── AuthContracts.cs
│       ├── DuesContracts.cs
│       ├── LoginContracts.cs
│       └── TreasurerContracts.cs
├── CoopManager.Api/
│   ├── CoopManager.Api.csproj
│   ├── Dockerfile
│   ├── Program.cs
│   ├── appsettings.json
│   ├── Domain/
│   │   ├── Enums.cs
│   │   └── Entities/
│   │       ├── Member.cs
│   │       ├── MonthlyDue.cs
│   │       └── DuesPayment.cs
│   ├── Infrastructure/
│   │   ├── CoopDbContext.cs
│   │   ├── Security/
│   │   │   └── JwtTokenService.cs
│   │   └── Seeding/
│   │       └── CoopDemoSeeder.cs
│   ├── Endpoints/
│   │   ├── AuthEndpoints.cs
│   │   ├── DuesEndpoints.cs
│   │   └── TreasurerEndpoints.cs
│   └── Migrations/
└── CoopManager.Web/
    ├── CoopManager.Web.csproj
    ├── Program.cs
    ├── appsettings.Development.json
    ├── Auth/
    │   ├── JwtAuthenticationStateProvider.cs
    │   └── JwtAuthorizationMessageHandler.cs
    ├── Services/
    │   ├── AuthApiClient.cs
    │   ├── DuesApiClient.cs
    │   └── TreasurerApiClient.cs
    └── Components/
        ├── App.razor
        ├── Routes.razor
        ├── MonthlyDuesPanel.razor
        ├── Layout/
        │   ├── MainLayout.razor
        │   └── NavMenu.razor
        └── Pages/
            ├── Login.razor
            ├── RegisterMember.razor
            ├── ChangePassword.razor
            ├── MemberDues.razor
            └── TreasurerDashboard.razor
```

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for PostgreSQL and containerized API execution)

### 1. Configure Environment Variables

Copy `.env.example` to `.env` and set your local database credentials, JWT signing key (minimum 32 characters), and demo seed password:

```bash
cp .env.example .env
```

### 2. Start PostgreSQL & the Backend API

```bash
docker compose up -d --build
```

On startup in `Development` mode, `CoopDemoSeeder` automatically applies EF Core migrations and seeds realistic cooperative members and multi-month dues schedules.

### 3. Run the Blazor Frontend

```bash
dotnet run --project CoopManager.Web/CoopManager.Web/CoopManager.Web.csproj --launch-profile http
```

The frontend is available at `http://localhost:5112`. Its default API base URL is
`http://localhost:5100`, as configured in:

- `CoopManager.Web/CoopManager.Web/appsettings.json` (interactive server host)
- `CoopManager.Web/CoopManager.Web.Client/wwwroot/appsettings.json` (WebAssembly client)

When running the API outside Docker, set `ASPNETCORE_URLS`, database and JWT
environment variables, then start it directly:

```bash
export ASPNETCORE_URLS='http://localhost:5100'
export DEMO_SEED_PASSWORD='<DEMO_PASSWORD>'
dotnet run --project CoopManager.Api/CoopManager.Api.csproj --launch-profile http
```

---

### 4. Local PostgreSQL & Migrations
 
- Local Postgres over Docker: If PostgreSQL is already active on localhost:5432, you don't need Docker for the database. Create coopmanager (CREATE DATABASE coopmanager;) and point ConnectionStrings__DefaultConnection to it.

- Avoid psql \l version mismatches: If a newer client hits an older server with column d.daticulocale does not exist, list databases via SQL (SELECT datname FROM pg_database WHERE datistemplate = false;) instead.

- EF Core Design & InitialCreate: CoopManager.Api needs Microsoft.EntityFrameworkCore.Design (10.0.*). In zsh, quote wildcard versions (--version '10.0.*') to prevent globbing errors, and keep dotnet ef migrations add InitialCreate on a single line without stray backslashes.

### Seeding & Npgsql Gotchas
- Demo password required: CoopDemoSeeder aborts on an empty database unless DemoSeed:DefaultPassword or DEMO_SEED_PASSWORD is set, keeping credentials out of source.

- Execution strategy & retries: NpgsqlRetryingExecutionStrategy rejects standalone user-initiated transactions. Wrap the idempotency check, entity setup, BeginTransactionAsync, SaveChangesAsync, and CommitAsync in CreateExecutionStrategy().ExecuteAsync(...), and clear the change tracker before retrying so duplicate keys or drifted sequences don't occur.

- UTC timestamps (timestamptz): Npgsql requires Offset = 0 for DateTimeOffset writes to timestamp with time zone. Keep seeded timestamps (baseTimestamp, paidTimestamp, CreatedAt, PaidAt) on TimeSpan.Zero (UTC) instead of local WAT (+01:00).

---

export ASPNETCORE_URLS='http://localhost:5000'
export DEMO_SEED_PASSWORD='<DEMO_PASSWORD>'
dotnet ef database update --project CoopManager.Api/CoopManager.Api.csproj --startup-project CoopManager.Api/CoopManager.Api.csproj
dotnet run --project CoopManager.Api/CoopManager.Api.csproj --no-launch-profile
---

## Demo Accounts

Use the password configured in `DEMO_SEED_PASSWORD` inside your `.env` file to test each role workflow:

| Email | Role | Pre-Seeded Demo Scenario |
| :--- | :--- | :--- |
| `tunde.adeyemi@coopdemo.ng` | `Member` | Paid (`2026-09`, `2026-10`), Partially Paid (`2026-11`), Pending (`2026-12`) |
| `ngozi.eze@coopdemo.ng` | `Member` | Overdue obligations (`2026-10`, `2026-11`) + Pending (`2026-12`) |
| `ibrahim.musa@coopdemo.ng` | `Member` | `MustChangePassword = true` (triggers forced password rotation on login) |
| `amina.bello@coopdemo.ng` | `Treasurer` | Access to `/treasurer` monthly collection totals & member status filters |
| `chinedu.okafor@coopdemo.ng` | `Admin` | Full administrative and treasurer visibility |

---

## API Endpoints Overview

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/register` | Anonymous | Register a new member and initialize current monthly due |
| `POST` | `/api/auth/login` | Anonymous | Authenticate member and issue JWT access token |
| `POST` | `/api/auth/change-password` | Authenticated | Verify current password, update hash, and clear rotation flag |
| `GET` | `/api/dues/current-and-upcoming` | Authenticated | List signed-in member's monthly dues obligations |
| `GET` | `/api/dues/history` | Authenticated | List confirmed payment receipts for signed-in member |
| `POST` | `/api/dues/pay` | Authenticated | Record full or partial dues payment inside a DB transaction |
| `GET` | `/api/treasurer/overview` | `Treasurer`, `Admin` | Retrieve monthly collection summaries and all members' statuses |
