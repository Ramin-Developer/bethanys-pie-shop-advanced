# Testing Roadmap

Tracks the automated-testing work for the Bethany's Pie Shop Advanced solution:
what has been implemented and what remains.

## Status

- The solution targets .NET 10 and uses xUnit v3 with Microsoft.Testing.Platform.
- On 2026-12-02, the full solution run passed **23 unit tests and 25 integration tests**.
- Coverage was collected separately for the unit and integration test assemblies. See the snapshot below; it is not a combined solution coverage percentage.
- Next testing work includes async-queryable service tests and automated coverage reporting.

## Implemented

- [x] **Integration tests** (`BethanysPieShopAdvanced.IntegrationTests`) — end-to-end
  controller/API coverage against an in-memory database (`CustomWebApplicationFactory`).
- [x] **xUnit1051 compliance** — all async test calls pass
  `TestContext.Current.CancellationToken`.
- [x] **CA1816 compliance** — all `Dispose()`/`DisposeAsync()` methods call
  `GC.SuppressFinalize(this)`.
- [x] **Code hygiene** — redundant `using` directives removed, global usings consolidated
  into `Usings.cs`, primary constructors + file-scoped namespaces applied to test classes.
- [x] **Unit test project** (`BethanysPieShopAdvanced.UnitTests`, xUnit v3 + NSubstitute +
  AwesomeAssertions):
  - [x] `PieServiceTests` — `GetPieByIdAsync`, `GetPieByNameAsync`, `AddPieAsync`
	(null / empty / duplicate / valid), `GetPiesCountAsync`.
  - [x] `CategoryServiceTests` — `GetCategoriesAsync`, `GetCategoryByIdAsync`
	(validation / not-found / happy), `FindCategoryByTypeAsync`, `GetCategioryCountAsync`,
	`UpdateCategoryAsync` null guard, `DeleteCategoryAsync` not-found.
  - Current status: **23 tests passing**.

## Planned / TODO

- [ ] **Async-queryable service tests** ([#44](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/issues/44)) — cover service query, pagination, sorting, search, update, and delete paths with a reliable async-capable query provider.
- [ ] **Repository tests** ([#45](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/issues/45)) — cover sorting, paging, search, and concurrency handling. Use a deterministic concurrency setup; the EF Core InMemory provider does not necessarily reproduce SQL Server concurrency semantics.
- [ ] **Automatic code coverage** ([#43](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/issues/43)) — publish per-project summaries and coverage artifacts in GitHub Actions. Consider thresholds after agreeing on exclusions and baselines.
- [ ] **Regression guard** ([#49](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/issues/49)) — evaluate targeted analyzer severity settings in CI so the xUnit1051/CA1816 fixes cannot silently regress.

## Coverage snapshot

The following line / branch coverage is from separate Coverlet runs on 2026-12-02. It is not combined: a line covered by either suite cannot be determined by adding these percentages. Admin and AppHost were not instrumented; generated and migration code is included.

| Area | Unit | Integration |
| --- | ---: | ---: |
| BusinessLogic | 38.2% / 30.8% | 40.6% / 28.2% |
| Common | 20.8% / 0% | 46.0% / 4.8% |
| DataAccess | 0% / 0% | 18.2% / 20.5% |
| Shared | Not instrumented | 56.2% / 30.9% |
| WebApi | Not instrumented | 16.0% / 5.4% |

For a local Windows snapshot, build the solution and run each assembly separately with its existing Coverlet collector. `dotnet test --collect` is a VSTest option and does not work with the configured Microsoft.Testing.Platform runner.

```powershell
dotnet build BethanysPieShopAdvanced.App.slnx
$collector = Join-Path $env:USERPROFILE '.nuget\packages\coverlet.collector\10.1.1\build\netstandard2.0'
dotnet vstest BethanysPieShopAdvanced.UnitTests\bin\Debug\net10.0\BethanysPieShop.UnitTests.dll "--TestAdapterPath:$collector" '--collect:XPlat Code Coverage' '--ResultsDirectory:TestResults\unit'
dotnet vstest BethanysPieShopAdvanced.IntegrationTests\bin\Debug\net10.0\BethanysPieShop.IntegrationTests.dll "--TestAdapterPath:$collector" '--collect:XPlat Code Coverage' '--ResultsDirectory:TestResults\integration'
```

These runs produce Cobertura XML attachments. Update the collector path if its centrally managed version changes. CI currently builds and runs tests but does not publish coverage.

## Notes

- Central package management is in `Directory.Packages.props`; add test package versions
  there and reference without versions in project files.
- Follow the solution convention: one `Usings.cs` per project for global usings,
  file-scoped namespaces, and primary constructors where applicable.
