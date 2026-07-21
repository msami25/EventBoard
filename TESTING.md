# Testing and Coverage

This document records the verified backend test and coverage run performed on
2026-07-21 for branch `feature/testing-coverage-v2`.

## Commands

Run from the repository root:

```powershell
dotnet build backend/EventBoard.Api.csproj
dotnet test EventBoard.Tests/EventBoard.Tests.csproj
dotnet test EventBoard.Tests/EventBoard.Tests.csproj --collect:"XPlat Code Coverage"
reportgenerator `
  -reports:"EventBoard.Tests/TestResults/9a649ff9-db9a-46c0-8e06-f04858942928/coverage.cobertura.xml" `
  -targetdir:"CoverageReport" `
  -reporttypes:"Html"
```

## Verified results

| Result | Verified value |
| --- | ---: |
| Backend build | Passed, 0 warnings, 0 errors |
| Tests | 46 passed, 0 failed, 0 skipped |
| Overall backend line coverage | 23.53% (621/2639) |
| Overall backend branch coverage | 21.81% (48/220), from Cobertura XML |
| HTML summary branch coverage | 22.6% (48/212) |
| `AuthService` line coverage | 100% (218/218) |
| `AuthService` branch coverage | 100% (24/24) |
| `EventService` line coverage | 100% (22/22) |
| `EventService` branch coverage | 100% (4/4) |

The Cobertura root contains eight more valid branches than ReportGenerator's
HTML summary. The HTML report was generated directly from the listed XML and
reports the same 48 covered branches, but ReportGenerator excludes those eight
branches from its displayed denominator. The Cobertura value is used as the
authoritative overall branch percentage.

## Requirement interpretation

- Overall backend coverage above 80%: **No**.
- At least two selected services above 80%: **Yes**.
- Official service targets: `AuthService` and `EventService`.

The assignment meets an 80% target only if the target applies to two selected
services. It does not meet an 80% whole-backend target.

## Reports and evidence

- Fresh XML: `EventBoard.Tests/TestResults/9a649ff9-db9a-46c0-8e06-f04858942928/coverage.cobertura.xml`
- Fresh HTML: `CoverageReport/index.html`
- Auth service HTML: `CoverageReport/EventBoard.Api_AuthService.html`
- Event service HTML: `CoverageReport/EventBoard.Api_EventService.html`
- Overall summary screenshot: `docs/evidence/overallcoverage.png`
- Selected-services table screenshot: `docs/evidence/coveragereportstats.png`
- Auth service screenshot: `docs/evidence/authservice.png`
- Event service screenshot: `docs/evidence/eventservice.png`
- Report generated: 2026-07-21 12:40:43 +05:00

`TestResults` and `CoverageReport` are intentionally ignored because they are
generated artifacts. Re-run the commands above to reproduce them.

## Test classification

- `AuthControllerTests` remains a controller unit-test class. It verifies HTTP
  result and cookie behavior while mocking `IAuthService`.
- `AuthServiceTests` invokes `AuthService` directly with mocked repositories,
  token services, and blacklist behavior.
- `EventServiceTests` invokes `EventService` directly with a mocked event
  repository.

## Known coverage gaps

Overall coverage remains low because most controllers, repositories, EF Core
data initialization, weather integration, file-storage branches, and program
startup are not comprehensively unit-tested. Improving the whole-backend number
would require additional meaningful tests in those areas; production code was
not distorted solely to inflate coverage.
