# Testing Roadmap

Tracks the automated-testing work for the Bethany's Pie Shop Advanced solution:
what has been implemented and what remains.

## Status

- The solution targets .NET 10 and uses xUnit v3 with Microsoft.Testing.Platform.
- The full solution has **59 unit tests and 37 integration tests** (96 tests total).
- CI collects coverage separately for unit and integration assemblies, publishes a per-project summary, and uploads Cobertura reports.
- Admin MVC integration tests exercise rendered UI routes and anti-forgery-protected pie/category form submissions against an isolated in-memory database.
- The unit suite covers async-queryable service operations and repository sorting, paging, search, update, and delete behavior.
- SQL-backed Aspire verification has been performed manually; it is not part of the automated integration suite.
- Test-project builds treat xUnit1051 and CA1816 as errors; category tests explicitly report missing expected seed data.
- CI enforces separate suite-wide coverage floors to guard the agreed baseline.

## Implemented

- [x] **Integration tests** (`BethanysPieShopAdvanced.IntegrationTests`) — end-to-end
  API and Admin MVC coverage against isolated in-memory databases (`CustomWebApplicationFactory` and `AdminWebApplicationFactory`).
- [x] **Swagger endpoints** — development JSON and UI are available, catalog operations appear in the document, and neither endpoint is exposed in production.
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
  - [x] Async-queryable unit coverage — pie query, pagination, sorting, search, update, and delete paths.
  - [x] Deeper category update/delete coverage — matching, duplicate, empty-list, and has-pies branches.
  - [x] `PieRepositoryTests` — all sort options, paging, search across name/descriptions and category filter, update/delete success and missing cases.
  - [x] Concurrency handling — deterministic `DbUpdateConcurrencyException` from a test context; verifies zero rows returned and stored data unchanged. This does not claim that EF InMemory reproduces SQL Server concurrency.
  - Current status: **59 unit tests passing**.

## Planned / TODO

### Next session

- [ ] **Coverage review** — collect fresh unit and integration coverage using the existing CI procedure; identify meaningful uncovered behaviors and prioritize tests without treating percentages alone as the goal.
- [ ] **Readability and refactoring review** — identify and prioritize maintainability improvements, preserve existing behavior, and add or strengthen regression tests where needed before refactoring.
- [ ] **Performance review** — establish a representative baseline, identify measured hotspots, and compare any proposed optimizations against that baseline while verifying correctness.

### Completed

- [x] **Async-queryable service tests** ([#44](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/issues/44)) — completed with a deterministic async-queryable provider and pie/category branch coverage.
- [x] **Repository tests** ([#45](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/issues/45)) — completed for pie sorting, paging, search, update, delete, missing records, and deterministic concurrency-exception handling.
- [x] **Real SQL Server Aspire smoke test** ([#46](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/issues/46)) — manually verified migrations, seeded data, and isolated connection-string propagation to both apps under the HTTP and HTTPS AppHost profiles. Reproduction steps are in the [README](../README.md#real-sql-server-verification); this is not automated SQL test coverage.
- [x] **Coverage thresholds** — enforce the agreed independent unit and integration baseline floors without changing Coverlet exclusions.
- [x] **Regression guard** ([#49](https://github.com/Ramin-Developer/bethanys-pie-shop-advanced/issues/49)) — `.editorconfig` promotes xUnit1051 and CA1816 to errors in the unit and integration test projects, including CI builds, without changing unrelated diagnostic severities.

## Coverage snapshot

The following line / branch coverage is from separate Coverlet runs on 2026-12-02 after 59 unit tests and 37 integration tests. It is not combined: a line covered by either suite cannot be determined by adding these percentages. Admin is now instrumented by the integration suite; AppHost remains uninstrumented. Generated and migration code is included.

| Area | Unit | Integration |
| --- | ---: | ---: |
| BusinessLogic | 83.2% / 64.1% | 52.6% / 34.6% |
| Common | 31.6% / 0.0% | 49.0% / 5.3% |
| DataAccess | 17.8% / 54.0% | 18.8% / 24.3% |
| Shared | Not instrumented | 56.9% / 38.1% |
| WebApi | Not instrumented | 67.0% / 44.4% |
| Admin | Not instrumented | 33.3% / 34.8% |

### Reproduce the CI report

Install Python 3, restore and build the solution, then run all tests and collect coverage from the repository root:

Visual Studio's **CoverageTools** Python project includes the coverage scripts and sets the repository root as its import search path. Install the **Python development** workload to use its IntelliSense. This tooling project is excluded from solution builds; .NET builds and CI do not require that workload. After pulling this change, reopen the solution so Visual Studio loads the Python project rather than analyzing the scripts as loose files.

```powershell
dotnet restore BethanysPieShopAdvanced.App.slnx
dotnet build BethanysPieShopAdvanced.App.slnx --configuration Release --no-restore
dotnet test --solution BethanysPieShopAdvanced.App.slnx --configuration Release --no-build --no-restore
python -m unittest discover -s scripts -t . -p 'test_coverage.py'
python scripts\coverage.py --configuration Release
python scripts\check_coverage.py
```

The script uses the centrally managed Coverlet collector and runs each test assembly separately through VSTest. Do not run other tests or builds concurrently against the same output directories: Coverlet temporarily instruments assemblies in place. `dotnet test --collect` is a VSTest option and does not work with the configured Microsoft.Testing.Platform runner. The script writes `unit.cobertura.xml`, `integration.cobertura.xml`, and `summary.md` under `TestResults\coverage`; CI publishes the summary in the job and uploads those files as the `coverage-reports` artifact before checking the floors. Pass `--output <directory>` to select another location and `--input <directory>` to check that location.

The coverage gate compares the exact covered/valid counts in each suite-wide report, not rounded percentages: unit requires at least **29% line / 52% branch**, and integration requires **37% line / 28% branch**. Both reports and nonzero valid line and branch counts are required. These are baseline regression floors, not aspirational coverage targets.

The report uses Coverlet's default exclusions; generated and migration code is included. An assembly absent from a suite's Cobertura report is marked **Not instrumented** rather than 0%. AppHost is not exercised by these test suites and is not measured by the gate. Separate percentages cannot be added to compute combined coverage; the gate does not enforce per-assembly floors.

## Notes

- Central package management is in `Directory.Packages.props`; add test package versions
  there and reference without versions in project files.
- Follow the solution convention: one `Usings.cs` per project for global usings,
  file-scoped namespaces, and primary constructors where applicable.
