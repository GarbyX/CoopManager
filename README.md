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
├── vercel.json
├── scripts/
│   └── vercel-build.sh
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
    ├── CoopManager.Web/              # Local ASP.NET Core host
    │   ├── CoopManager.Web.csproj
    │   ├── Program.cs
    │   └── Components/App.razor
    └── CoopManager.Web.Client/       # Standalone Blazor WebAssembly app
        ├── CoopManager.Web.Client.csproj
        ├── App.razor
        ├── Program.cs
        ├── Components/
        │   ├── Layout/
        │   ├── Pages/
        │   └── MonthlyDuesPanel.razor
        ├── Pages/Treasurer.razor
        ├── Services/
        └── wwwroot/
            ├── index.html
            ├── app.css
            └── appsettings.json
```

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL 17 or later (Docker is optional)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (only if using the Docker Compose setup below)

### 1. Configure Environment Variables

Copy `.env.example` to `.env` and set your local database credentials, JWT signing key (minimum 32 characters), and demo seed password:

```bash
cp .env.example .env
```

Generate the JWT signing key and demo password locally (run each command and
copy its output):

```bash
openssl rand -base64 48
openssl rand -base64 18
```

Use the first output as `JWT_KEY` and the second as `DEMO_SEED_PASSWORD` in
`.env`. The demo password is the initial password shared by all seeded demo
accounts. For a no-Docker setup, put these values in `Jwt.Key` and
`DemoSeed.DefaultPassword` in `CoopManager.Api/appsettings.Development.json`
instead. Keep these secrets local; do not commit them.

### 2. Run PostgreSQL & the Backend API with Docker

```bash
docker compose up --build -d
docker compose ps
```

Compose starts PostgreSQL and builds/runs the API container. The API is available
at `http://localhost:5100`; the database is exposed on host port `5432` by
default. If that port is already in use, change `POSTGRES_PORT` in `.env`.

In `Development` mode, the API applies EF Core migrations and seeds demo
members and dues schedules on startup. To inspect startup logs or stop the
containers:

```bash
docker compose logs -f coop-api
docker compose down
```

### 3. Run the Blazor Frontend

The current Compose setup runs PostgreSQL and the API in Docker; run the
frontend on the host with the .NET SDK:

```bash
dotnet run --project CoopManager.Web/CoopManager.Web/CoopManager.Web.csproj --launch-profile http
```

The frontend is available at `http://localhost:5112`. Its default API base URL is
`http://localhost:5100`. For this local host, the API URL is configured in:

- `CoopManager.Web/CoopManager.Web.Client/wwwroot/appsettings.json`

### Run the full application without Docker

Install and start PostgreSQL locally, then create the application database
(skip this if it already exists):

```bash
createdb -h localhost -p 5432 -U postgres coopmanager_db
```

`createdb` prompts for the PostgreSQL password. Configure the API in
`CoopManager.Api/appsettings.Development.json` (this local file is git-ignored):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=coopmanager_db;Username=postgres;Password=<YOUR_POSTGRES_PASSWORD>"
  },
  "Jwt": {
    "Key": "<YOUR_SECRET_KEY_AT_LEAST_32_CHARACTERS_LONG>",
    "Issuer": "CoopManager.Api",
    "Audience": "CoopManager.Web"
  },
  "DemoSeed": {
    "DefaultPassword": "<YOUR_DEMO_PASSWORD>"
  },
  "Cors": {
    "AllowedOrigin": "http://localhost:5112"
  }
}
```

Generate the `Jwt.Key` and `DemoSeed.DefaultPassword` values with the commands
in step 1 and replace their placeholders above. Use a key of at least 32
characters; use the demo password to sign in to the pre-seeded demo accounts.

Start the API in one terminal. On startup it applies migrations and seeds demo
data when the database is empty:

```bash
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5100 \
  dotnet run --project CoopManager.Api/CoopManager.Api.csproj --no-launch-profile
```

In a second terminal, start the Blazor frontend:

```bash
dotnet run --project CoopManager.Web/CoopManager.Web/CoopManager.Web.csproj --launch-profile http
```

Open `http://localhost:5112`. The frontend uses the API at
`http://localhost:5100`. Stop each process with `Ctrl+C`.

### Deploy the WebAssembly frontend to Vercel with Supabase PostgreSQL

The Blazor UI now builds as a standalone WebAssembly static site. Vercel hosts
that frontend only; the ASP.NET API must remain on a .NET-capable host. The
existing API can use Supabase as its PostgreSQL provider. Authentication and
authorization continue to run through the CoopManager API; this setup does not
move user auth into Supabase Auth.

#### Deploy the API to Render

1. Create a Supabase project. In its **Connect** dialog, choose **Session
   pooler** and copy the endpoint details. Render is configured to serve the
   API on port `10000`; the pooler connection should use port `5432`.
2. In the Supabase PostgreSQL connection string, use the pooler host,
   `Username=postgres.<project-ref>`, `Database=postgres`, and your database
   password. Configure it in Npgsql key/value format, for example:

   ```text
   Host=<pooler-host>;Port=5432;Database=postgres;Username=postgres.<project-ref>;Password=<database-password>;SSL Mode=Require
   ```

   `SSL Mode=Require` encrypts the connection. For certificate verification,
   configure Supabase's root certificate and use `SSL Mode=VerifyFull`.
   Keep this connection string private. Never put it, a database password, or
   a Supabase secret/service-role key in the WebAssembly app.
3. In Render, create a **Blueprint** for this repository and select the branch
   containing `render.yaml`. The blueprint creates the API Docker web service
   and supplies non-secret configuration. Enter the Npgsql connection string
   and a strong `DEMO_SEED_PASSWORD` when Render prompts for the two private
   values. Render generates the `Jwt__Key`.
4. This demo configuration sets `DEMO_SEED_ENABLED=true`. On the first API
   startup, the app applies EF Core migrations and seeds the sample accounts
   if the database has no members. Use only a dedicated demo database. The
   configured `DEMO_SEED_PASSWORD` is shared by the demo accounts; provide it
   only to people who should access the demo. To avoid seeded accounts, set
   `DEMO_SEED_ENABLED=false` and apply migrations separately before starting
   the API.
5. Wait for the Render service to become live and copy its public HTTPS URL.
   Render's free web service may sleep when idle and take time to wake up.

#### Deploy the frontend to Vercel

1. Import this repository in Vercel with the repository root as the **Root
   Directory**. The root `vercel.json` publishes
   `publish/wwwroot` and configures client-side route fallback. The build script
   installs the .NET 10 SDK if needed, publishes the standalone client, and
   writes the API URL into the generated browser configuration.
2. Add `API_BASE_URL` to the Vercel project's Production environment (and
   Preview if needed), using the Render API's public HTTPS URL. Do not use
   `localhost`.
3. The Render Blueprint sets `Cors__AllowedOrigin` to
   `https://coopmanager-eight.vercel.app`. If Vercel assigns a different
   production domain, update that API environment variable to the exact site
   origin (scheme and hostname, no path), then redeploy the API.
4. Trigger a Vercel deployment.

To build the deployable static site locally, run:

```bash
API_BASE_URL=https://your-render-api.onrender.com bash scripts/vercel-build.sh
```

The generated site is in `publish/wwwroot`. The API must allow the Vercel
origin through CORS; changing the Vercel domain requires updating
`Cors__AllowedOrigin` on Render. CoopManager accesses Postgres only through its
API; if you expose tables through Supabase's Data API, enable and verify RLS
policies before allowing client access.

---

### 4. Local PostgreSQL & Migrations
 
- Local PostgreSQL: The no-Docker procedure above uses a PostgreSQL server on localhost:5432. Update the API connection string if your local server uses another port, database, or role.

#### Check PostgreSQL and database status

Use the configured host port below (`5432` by default; use your `POSTGRES_PORT`
if it differs) to verify that PostgreSQL is accepting connections and inspect
the application database:

```bash
pg_isready -h localhost -p 5432 -U postgres -d coopmanager_db
psql -h localhost -p 5432 -U postgres -d coopmanager_db -W
```

`psql` prompts for the PostgreSQL password. At its prompt, run:

```sql
\conninfo
\dt
SELECT "MigrationId" FROM "__EFMigrationsHistory" ORDER BY "MigrationId";
SELECT 'members' AS table_name, COUNT(*) AS row_count FROM members
UNION ALL
SELECT 'monthly_dues', COUNT(*) FROM monthly_dues
UNION ALL
SELECT 'dues_payments', COUNT(*) FROM dues_payments;
\q
```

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

All seeded demo accounts share one password: use `DemoSeed:DefaultPassword` in
`CoopManager.Api/appsettings.Development.json` for the no-Docker setup, or
`DEMO_SEED_PASSWORD` in `.env` for Docker.

| Email | Role | Pre-Seeded Demo Scenario |
| :--- | :--- | :--- |
| `tunde.adeyemi@coopdemo.ng` | `Member` | Paid (`2026-09`, `2026-10`), Partially Paid (`2026-11`), Pending (`2026-12`) |
| `ngozi.eze@coopdemo.ng` | `Member` | Overdue obligations (`2026-10`, `2026-11`) + Pending (`2026-12`) |
| `ibrahim.musa@coopdemo.ng` | `Member` | `MustChangePassword = true` (triggers forced password rotation on login) |
| `funke.balogun@coopdemo.ng` | `Member` | Fully paid through `2026-12` |
| `amina.bello@coopdemo.ng` | `Treasurer` | Access to `/treasurer` monthly collection totals & member status filters |
| `chinedu.okafor@coopdemo.ng` | `Admin` | Full administrative and treasurer visibility |

## Member Profile

After signing in, open **Profile** in the navigation to edit your first name,
last name, and phone number. Email address and membership number are read-only.

The profile page offers five outline avatar choices: two blue male styles, two
pink female styles, and one neutral undisclosed style. To use a photo instead,
select a PNG, JPEG, or WebP image no larger than 2 MB. The API checks the image
signature and stores it in PostgreSQL with the member account. Use **Use
selected outline avatar** to remove the uploaded photo and return to the chosen
default.

Currency is a per-member display preference, with British pounds (GBP) as the
default. The selector supports GBP, USD, EUR, NGN, CAD, and AUD. Changing it
updates currency formatting only; it does not convert recorded dues, payments,
or balances using exchange rates.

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
