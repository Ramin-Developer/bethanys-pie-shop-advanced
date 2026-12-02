# Testing Roadmap

Tracks the automated-testing work for the Bethany's Pie Shop Advanced solution:
what has been implemented and what remains.

## Status

- The solution targets .NET 10 and uses xUnit v3 with Microsoft.Testing.Platform.
- On 2026-12-02, the full solution run passed **23 unit tests and 25 integration tests**.
- CI collects coverage separately for unit and integration assemblies, publishes a per-project summary, and uploads Cobertura reports.
- Next testing work includes async-queryable service tests and repository tests.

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
- [ ] **Coverage thresholds** — agree on exclusions and baselines before introducing a threshold gate.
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

### Reproduce the CI report

Install Python 3, restore and build the solution, then run all tests and collect coverage from the repository root:

```powershell
dotnet restore BethanysPieShopAdvanced.App.slnx
dotnet build BethanysPieShopAdvanced.App.slnx --configuration Release --no-restore
dotnet test --solution BethanysPieShopAdvanced.App.slnx --configuration Release --no-build --no-restore
python -m unittest discover -s scripts -p 'test_coverage.py'
python scripts\coverage.py --configuration Release
```

The script uses the centrally managed Coverlet collector and runs each test assembly separately through VSTest. Do not run other tests or builds concurrently against the same output directories: Coverlet temporarily instruments assemblies in place. `dotnet test --collect` is a VSTest option and does not work with the configured Microsoft.Testing.Platform runner. The script writes `unit.cobertura.xml`, `integration.cobertura.xml`, and `summary.md` under `TestResults\coverage`; CI publishes the summary in the job and uploads those files as the `coverage-reports` artifact. Pass `--output <directory>` to select another location.

The report uses Coverlet's default exclusions; generated and migration code is included. An assembly absent from a suite's Cobertura report is marked **Not instrumented** rather than 0%. Admin and AppHost are not exercised by these test suites. Separate percentages cannot be added to compute combined coverage. No coverage threshold is enforced.

## Notes

- Central package management is in `Directory.Packages.props`; add test package versions
  there and reference without versions in project files.
- Follow the solution convention: one `Usings.cs` per project for global usings,
  file-scoped namespaces, and primary constructors where applicable.
