# CoopManager
Full-stack Cooperative Society Management system built end-to-end in C# (.NET 10, ASP.NET Core Web API, Blazor, Entity Framework Core &amp; PostgreSQL). Features dynamic member onboarding, JWT RBAC, forced password rotation, transactional monthly dues payments and a Treasurer analytics dashboard.

‘’’text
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
‘’’
