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
dotnet run --project CoopManager.Web
```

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
