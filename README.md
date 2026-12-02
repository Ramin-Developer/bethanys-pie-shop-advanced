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
- **xUnit**, **NSubstitute**, and **AwesomeAssertions** for testing
- **Central Package Management** (`Directory.Packages.props`)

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

The dashboard lists the Admin and Web API resources with their endpoints, logs, and traces.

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
