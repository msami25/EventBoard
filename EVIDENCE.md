# Validation and Evidence Record

## Evidence policy

This record contains reproducible commands and textual results. It distinguishes automated output, operator observations, prior phase runtime evidence, and human artifacts that do not yet exist. No secrets, tokens, cookies, database files, uploads, logs, or screenshots are committed.

## Environment

- Validation date: 2026-07-20
- Time zone: Asia/Karachi
- Branch: `feature/gate-phase-8-documentation-evidence`
- Host shell: Windows PowerShell
- .NET SDK: `10.0.301` targeting `net8.0`
- Node.js: `v24.14.0`
- npm: `11.13.0`
- Docker: `29.6.1`, build `8900f1d`
- Docker Compose: `v5.3.0`
- Container engine: Docker Desktop Linux containers on WSL2

## Required validation results

| Command | Result | Exact evidence |
|---|---|---|
| `git status` | Passed | Clean at phase start |
| `git branch --show-current` | Passed | `feature/gate-phase-8-documentation-evidence` |
| `dotnet build backend/EventBoard.Api.csproj` | Passed after permitted restore retry | Build succeeded; 0 warnings, 0 errors; 8.42 seconds |
| `dotnet test EventBoard.Tests/EventBoard.Tests.csproj` | Passed | 88 passed, 0 failed, 0 skipped, 88 total; test duration 3 seconds |
| `npm run build --prefix event-board-frontend` | Passed | Vite 8.1.4; 111 modules transformed; built in 537 ms |
| `docker compose config` | Passed | Resolved configuration parsed successfully; output suppressed to avoid printing resolved secrets |
| `docker compose build` | Passed | `eventboard-api` and `eventboard-frontend` built successfully using cached layers |

The first backend build attempt could not reach `https://api.nuget.org/v3/index.json` because the command sandbox denied the socket (`NU1301`). The same command was immediately rerun with permitted host network access and passed; this was an environment restriction, not a source failure.

## Unsuppressed warnings

The backend build emitted no warnings. The test project compiled with four nullable warnings:

- `EventBoard.Tests/IntegrationTests/EventsApiTests.cs(43,25)`: `CS8602`
- `EventBoard.Tests/UnitTests/EventServiceTests.cs(46,27)`: `CS8600`
- `EventBoard.Tests/UnitTests/EventServiceTests.cs(49,85)`: `CS8604`
- `EventBoard.Tests/UnitTests/EventServiceTests.cs(87,87)`: `CS8600`

The Docker API logs also report that Data Protection keys are stored inside the container without an XML encryptor and that HTTPS redirection cannot determine an HTTPS port. These are documented deployment limitations, not hidden from the acceptance record.

## Phase 8 operator checks

### Browser observations

The Docker-hosted UI at `http://localhost:8080` was exercised without creating screenshots:

- Public event list and event detail rendered.
- Admin statistics, users, events, categories, and RSVP routes rendered under the admin layout.
- Alice's My Dashboard rendered separate My Events and My RSVPs sections.
- The authenticated user event-creation form rendered with required image input.
- Alice's Rock Fest RSVP changed from Maybe to Yes; aggregate counts changed from `1/1/1` to `2/0/1`; the original Maybe state and counts were then restored.
- A normal user navigating to `/admin` was redirected to `/dashboard`.
- Anonymous navigation to `/dashboard` and `/admin` redirected to `/login`.
- No browser console errors were captured during the final anonymous route-protection check.
- Weather rendered its graceful unavailable state because no external API key was configured.

### API status checks

| Check | Status |
|---|---:|
| Public events | 200 |
| Missing event | 404 |
| Invalid login | 401 |
| Anonymous personal dashboard | 401 |
| Anonymous admin statistics | 401 |
| User personal events | 200 |
| User personal RSVPs | 200 |
| Normal user admin statistics | 403 |
| Admin statistics | 200 |
| Admin users | 200 |
| Admin RSVP list | 200 |
| Event POST without required multipart media type | 415 |

At capture time, `sqlserver`, `api`, and `frontend` were all reported healthy by `docker compose ps`. The frontend was exposed at `localhost:8080`; API port 8080 and SQL Server port 1433 remained internal.

## Phase 7 deployment evidence reused by Phase 8

The immediately preceding Docker phase was executed in the same workspace on 2026-07-20 and recorded:

- Compose configuration passed.
- Both application images built.
- All three primary services became healthy.
- All five EF Core migrations applied.
- Clean seed counts were 5 categories, 4 users, 10 events, 12 RSVPs, and 7 favorites.
- Re-running startup left one seeded admin and no duplicate category names.
- Seeded admin login, My Dashboard, Admin Panel, and Admin Statistics passed.
- Anonymous admin API returned `401`; a normal user returned `403`.
- An identifiable event and valid PNG were created through the API.
- After `docker compose down` and `docker compose up -d`, the same database record and image returned successfully.
- A separate `eventboard-cleanverify` project on port 18080 applied all migrations and seeds to new disposable volumes.
- Only the disposable clean-verification volumes were deleted; the primary data volumes remained.

The persistent verification record remains local development data and is not a Git artifact.

## Automated coverage map

The 88-test suite includes authentication, authorization enforcement, safe response DTOs, admin user management, admin statistics, RSVP uniqueness/counts, user dashboard isolation, authenticated event ownership, file validation/path containment, migration-related seed idempotence, and public event behavior. See `ACCEPTANCE-MATRIX.md` for criterion-level mapping.

## Human evidence still required

- Loom recording using the sequence in `UAT-PLAN.md`.
- Optional sanitized screenshots if an assessor requires still images.
- External storage link and reviewer/date entry for the finished recording.

These items are pending and are not represented as completed evidence.

## Known limitations

1. Docker exposes HTTP only; production TLS termination is not configured.
2. ASP.NET Data Protection keys are not persisted or encrypted in Compose.
3. The access-token blacklist is in memory and resets with the API process.
4. The configured container health probe uses `GET /api/events`; there is no dedicated `/health` contract.
5. CORS is fixed to the Vite development origin for host development.
6. Weather depends on an optional external key and network availability.
7. The repository contains a development-only JWT signing value and development seed credentials; neither is appropriate for shared or production environments.
8. Existing legacy backend documentation includes stale examples and production-readiness wording; root documents and current source are authoritative.
9. Four nullable warnings remain in test code as listed above.

## Final evidence sign-off template

| Field | Value |
|---|---|
| Validator | Pending human name |
| Validation date | 2026-07-20 machine checks; Loom pending |
| Commit | Populate after documentation commit |
| Loom URL | Pending; store outside Git if access-controlled |
| Result | Machine gates passed; human recording pending |
