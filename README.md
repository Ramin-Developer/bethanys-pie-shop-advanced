# Bethany's Pie Shop — Advanced

[![CI](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/actions/workflows/ci.yml/badge.svg)](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/actions/workflows/ci.yml)

A layered **.NET 10** sample application for managing an online pie shop's catalog and orders, built to demonstrate clean architecture, modern ASP.NET Core, EF Core, a REST API, .NET Aspire orchestration, and integration testing.

> **Origin & attribution:** The domain and initial structure are based on Gill Cleeren's "Bethany's Pie Shop" training material. This repository extends that foundation with my own additions — a .NET 10 upgrade, a Web API layer, a .NET Aspire AppHost for orchestration, central package management, and an integration test suite. See [My Contributions](#my-contributions) below.

## Architecture

The solution follows a layered architecture with clear separation of concerns:

| Project | Responsibility |
| --- | --- |
| `BethanysPieShopAdvanced.Admin` | ASP.NET Core MVC admin UI (pies, categories, orders) |
| `BethanysPieShopAdvanced.WebApi` | REST API exposing pie/category resources |
| `BethanysPieShopAdvanced.BusinessLogic` | Service layer: validation, orchestration, DTO mapping |
| `BethanysPieShopAdvanced.DataAccess` | EF Core `DbContext`, repositories, entity configurations, migrations |
| `BethanysPieShopAdvanced.Shared` | Shared service configuration, mapping profiles, middleware, and initialization |
| `BethanysPieShopAdvanced.Common` | Shared DTOs, entities, exceptions, and helpers |
| `BethanysPieShop.AppHost` | .NET Aspire orchestration host (dashboard + service coordination) |
| `BethanysPieShopAdvanced.UnitTests` | xUnit service-layer unit tests |
| `BethanysPieShopAdvanced.IntegrationTests` | xUnit API integration tests with `WebApplicationFactory` |

Flow: **UI / API → BusinessLogic (services) → DataAccess (repositories) → SQL Server (EF Core)**, with DTOs mapped via Mapster and errors surfaced through strongly-typed custom exceptions.

## Tech Stack

- **.NET 10**, C# (primary constructors, file-scoped namespaces, nullable reference types)
- **ASP.NET Core MVC** (Admin) and a controller-based Web API
- **Entity Framework Core 10** (SQL Server)
- **Mapster** for entity ↔ DTO mapping
- **Aspire 17** for local orchestration and the developer dashboard
- **Swashbuckle 11** for the development-only Swagger UI (`/swagger`) and document (`/swagger/v1/swagger.json`)
- **xUnit**, **NSubstitute**, and **AwesomeAssertions** for testing
- **Central Package Management** (`Directory.Packages.props`)

The Web API uses Swashbuckle for Swagger generation, not `Microsoft.AspNetCore.OpenApi`. The latter's .NET 10 dependency constrains `Microsoft.OpenApi` to 2.x and conflicts with Swashbuckle 11's 3.x dependency; don't add both without re-evaluating compatibility.

### Dependency update review

The 2026-12-02 NuGet review found no known direct or transitive vulnerabilities from the configured NuGet source. `Microsoft.IdentityModel.JsonWebTokens` and `System.IdentityModel.Tokens.Jwt` are kept aligned at 8.25.0, a compatible .NET 10 update. This is a point-in-time scan, not a guarantee against future advisories.

The remaining direct updates reported were `Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore`, `Microsoft.AspNetCore.Mvc.Testing`, and the `Microsoft.EntityFrameworkCore` family (`Design`, `InMemory`, `SqlServer`, and `Tools` included): their latest 11.0.0 releases are deferred because the solution targets .NET 10; the compatible-version checks selected 10.0.15 for the core, diagnostics, and testing packages. Reassess the family together when considering a framework upgrade.

**Deferred follow-up: evaluate a coordinated .NET 11 upgrade in the near future.** .NET 10 LTS and .NET 11 STS are both supported until November 14, 2028 ([Microsoft support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)), so there is no immediate support deadline requiring migration. Before proceeding:

- [ ] Review .NET 11, ASP.NET Core, and EF Core breaking changes and verify dependency, SDK, Aspire, and deployment compatibility.
- [ ] Update target frameworks and the EF Core and ASP.NET Core package family together; reassess other dependencies and compatibility rather than forcing transitive versions.
- [ ] Update CI, developer prerequisites, and documentation as needed; build the solution and run unit and integration tests, including database and application startup checks.

Other newer versions are transitive rather than direct updates: SQL client and Azure/Identity dependencies, Aspire's gRPC/OpenTelemetry/Kubernetes dependencies, test-platform dependencies, Roslyn/build dependencies, and `Microsoft.OpenApi`. No current advisory calls for overriding them individually; forcing a direct version could change parent package compatibility. Reassess them with their parent packages or when a relevant advisory arises. Entries in `Directory.Packages.props` without a project reference are central version declarations, not installed direct packages. Swashbuckle compatibility was addressed separately in [#47](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/issues/47).

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Aspire CLI](https://aspire.dev/get-started/install-cli/) for AppHost orchestration
- SQL Server (LocalDB or a local/remote instance)
- Visual Studio 2026 or the `dotnet` CLI

### Database setup

Provide a SQL Server connection string as `ConnectionStrings:DefaultConnection` in local configuration or user secrets. For the AppHost, an environment variable also works and is passed to both applications:

```powershell
$env:ConnectionStrings__DefaultConnection = '<your SQL Server connection string>'
```

For standalone runs and EF tooling, configure the connection string for the relevant startup project. Apply EF Core migrations using a compatible `dotnet-ef` tool:

```powershell
dotnet ef database update --project BethanysPieShopAdvanced.DataAccess --startup-project BethanysPieShopAdvanced.Admin
```

### Run with .NET Aspire (recommended)

Set `BethanysPieShop.AppHost` as the startup project and run it. The Aspire dashboard opens automatically:

```powershell
dotnet run --project BethanysPieShop.AppHost
```

The dashboard lists the Admin and Web API resources with their endpoints, logs, and traces. The AppHost passes its `ConnectionStrings:DefaultConnection` to both applications. See [real SQL Server verification](#real-sql-server-verification) for an isolated setup and checks for both launch profiles.

### Real SQL Server verification

Use a new, dedicated database on a local SQL Server; do not point this smoke test at shared or production data. The following Windows example uses Windows authentication and `sqlcmd`. The account needs permission to create the database and apply migrations. The create command intentionally fails if the database already exists: choose a different name and replace it throughout the commands rather than reusing or deleting an unknown database. For other servers, configure an appropriate connection string locally without committing credentials.

```powershell
sqlcmd -S localhost -E -b -Q "CREATE DATABASE [BethanysPieShopVerification]"
if ($LASTEXITCODE -ne 0) { throw 'Database creation failed; choose a new database name or fix the SQL Server error.' }
$env:ConnectionStrings__DefaultConnection = 'Server=localhost;Database=BethanysPieShopVerification;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True'
dotnet run --project BethanysPieShop.AppHost --launch-profile http
```

Admin applies the existing migrations and seeds an empty database during startup. Check Admin's logs for initialization errors: initialization failures are logged and do not necessarily stop the app, and `/health` alone does not establish database connectivity. Confirm the migration history and seeded data in a separate terminal:

```powershell
sqlcmd -S localhost -E -d BethanysPieShopVerification -b -Q "SELECT MigrationId FROM dbo.__EFMigrationsHistory; SELECT COUNT(*) AS Pies FROM dbo.Pies; SELECT COUNT(*) AS Categories FROM dbo.Categories;"
```

A newly seeded database contains 16 pies and 3 categories. From the dashboard, open the Web API `/api/Pie` and Admin `/Pie/Index/` endpoints and confirm they display the seeded pies. The assigned ports and protocols can differ per resource; use the dashboard's actual endpoints. Trust the local development certificate if necessary (`dotnet dev-certs https --trust`).

To verify that **both** applications use this database rather than another similarly seeded database, insert a uniquely named temporary category and request its uncached detail endpoints. Set the two base URLs below to the endpoints shown in the dashboard and run the script in a separate PowerShell terminal. The script removes only its own record; if interrupted before cleanup, remove the printed marker record manually. Category list responses are cached, so use the detail endpoints rather than the list to check the marker.

```powershell
$adminBase = 'https://localhost:<admin-port>'
$apiBase = '<web-api-base-url>'
$marker = 'AspireVerification' + [guid]::NewGuid().ToString('N')
Write-Output "Temporary verification marker: $marker"
$id = 0
try {
    $output = & sqlcmd -S localhost -E -d BethanysPieShopVerification -b -h -1 -W -Q "SET NOCOUNT ON; INSERT dbo.Categories(Name, Description, DateAdded) OUTPUT INSERTED.Id VALUES ('$marker', 'Temporary Aspire verification', GETUTCDATE());"
    if ($LASTEXITCODE -ne 0 -or -not [int]::TryParse(([string]$output).Trim(), [ref]$id)) { throw 'Could not insert the verification marker.' }
    $api = (& curl.exe --fail --silent --show-error --max-time 5 "$apiBase/api/Category/$id") -join ''
    if ($LASTEXITCODE -ne 0 -or -not $api.Contains($marker)) { throw 'Web API did not return the marker.' }
    $admin = (& curl.exe --fail --silent --show-error --max-time 5 "$adminBase/Category/Details/$id") -join ''
    if ($LASTEXITCODE -ne 0 -or -not $admin.Contains($marker)) { throw 'Admin did not return the marker.' }
    Write-Output 'Both applications returned the verification marker.'
}
finally {
    if ($id -gt 0) {
        & sqlcmd -S localhost -E -d BethanysPieShopVerification -b -Q "DELETE dbo.Categories WHERE Id=$id AND Name='$marker';"
        if ($LASTEXITCODE -ne 0) { Write-Error "Remove the verification category with ID $id and name $marker manually." }
    }
}
```

Stop the AppHost, repeat with `--launch-profile https`, and use the new dashboard endpoints to repeat the checks. The HTTP profile permits unsecured local Aspire transport; use it only in a trusted development environment. The database is not automatically removed: delete it only when you have confirmed it is the dedicated database you created for this verification.

### Run a single project

```powershell
dotnet run --project BethanysPieShopAdvanced.Admin
dotnet run --project BethanysPieShopAdvanced.WebApi
```

## Tests

The solution uses Microsoft.Testing.Platform as configured in `global.json`:

```powershell
dotnet test --solution BethanysPieShopAdvanced.App.slnx
```

See the [testing roadmap](docs/TESTING-ROADMAP.md) for the latest test and coverage snapshot, coverage collection instructions, and remaining work. Follow-up tasks are tracked in the [GitHub issue backlog](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/issues).

## My Contributions

Additions and modernizations I made on top of the original course material:

- Upgraded the entire solution to **.NET 10**.
- Added a **Web API** project (`BethanysPieShopAdvanced.WebApi`).
- Added an **Aspire AppHost** for orchestration and observability, with local launch profiles.
- Replaced AutoMapper with Mapster and FluentAssertions with AwesomeAssertions.
- Built an **integration test suite** (happy-path and sad-path) with a custom `WebApplicationFactory` and database fixtures.
- Applied **custom generic exceptions** and consistent service-layer validation.

## License

This repository is for educational and portfolio purposes.
