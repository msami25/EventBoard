# Phase 1: Security Hardening

Assessment branch: `feature/production-readiness-gate`

## 1. SQL Injection

### Evidence found

- `backend/Data/EventRsvpReport.cs` used a fixed `SqlCommand` for RSVP
  reporting. Its date values were already typed parameters, and no concatenated
  user input was found.
- All other database access in the inspected controllers, services, and
  repositories uses EF Core LINQ or key lookups.

### Files changed

- `backend/Data/EventRsvpReport.cs`
- `backend/Controllers/ReportsController.cs`
- `backend/Program.cs`
- `EventBoard.Tests/IntegrationTests/ProductionSecurityHardeningTests.cs`

### Fix

The report now uses an injected `AppDbContext` and a translated EF Core LINQ
projection. This removes the raw SQL surface while preserving date filtering,
zero-count events, descending tally order, and both report routes.

### Verification

- `RsvpReport_HandlesSqlInjectionLikeStoredTextWithoutExecutingIt` submits a
  SQL-injection-like stored event title, verifies it is returned as data, and
  confirms the event table remains available.
- Full backend build and test results are recorded below.

Commit hash: 6535ed8

## 2. XSS

### Evidence found

- Event titles, descriptions, locations, category names, organizer names, RSVP
  identities, and dashboard content are rendered through normal React JSX text
  expressions.
- No `dangerouslySetInnerHTML`, direct `innerHTML`, or HTML parser use was found.
- SVG uploads are not allowed; accepted raster images are validated by
  extension, MIME type, size, signature, and generated server-side filename.

### Files changed

- `event-board-frontend/scripts/security-render.test.mjs`
- `event-board-frontend/package.json`
- `event-board-frontend/nginx.conf`
- `EventBoard.Tests/IntegrationTests/ProductionSecurityHardeningTests.cs`

### Fix

Existing escaped JSX rendering was retained without double-encoding stored
text. Nginx now sends `X-Content-Type-Options: nosniff` and a restrictive
referrer policy as defense in depth.

### Verification

- `user-generated event content renders as escaped text` server-renders an
  event card with script/image-handler payloads and verifies only escaped text
  is emitted.
- `PublicEventContent_RoundTripsAsInertTextWithoutRawHtmlInJson` verifies
  payloads remain data in an `application/json` response without application
  double-encoding.

Commit hash: 6535ed8

## 3. Missing Authentication and Authorization

### Evidence found

- Admin statistics, user management, reports, event mutation/image upload,
  category mutation, and the global RSVP list are protected by
  `[Authorize(Roles = "Admin")]`.
- Current-user, RSVP, event-creation, and logout operations require
  authentication.
- Swagger is enabled only in Development.

### Files changed

- `EventBoard.Tests/IntegrationTests/ProductionSecurityHardeningTests.cs`

### Fix

No authorization attribute was missing. The existing server-side controls were
retained and comprehensive regression coverage was added; client-side route
guards remain usability controls only.

### Verification

- `AdminEndpoints_RejectAnonymousAndNonAdminCallers` covers every admin
  controller family and event/category/user mutation surfaces, asserting 401
  for anonymous callers and 403 for authenticated non-admin users.
- Existing tests continue to cover protected dashboard, event creation, RSVP,
  user-management, statistics, and report endpoints.

Commit hash: 6535ed8

## 4. Sensitive Data Exposure

### Evidence found

- `backend/Data/DbInitializer.cs` contained reusable administrator and sample
  account passwords.
- Authentication services logged email addresses and raw exception messages.
- Frontend code logged Axios error objects that can include bearer headers.
- The default typed `HttpClient` logger could log the weather request URI,
  including the API key query value.
- The local populated `.env` and development settings are ignored by Git; no
  value from either file was copied into this report.
- Public/admin DTO tests already verified that password hashes, refresh tokens,
  authentication versions, and navigation graphs are not returned.

### Files changed

- `backend/Data/DbInitializer.cs`
- `backend/Program.cs`
- `backend/Services/AuthService.cs`
- `backend/Services/JwtTokenService.cs`
- `backend/Services/WeatherService.cs`
- `backend/appsettings.json`
- `docker-compose.yml`
- `.env.example`
- `README.md`
- affected historical Markdown examples under `backend/docs/`
- frontend files that previously logged request error objects under
  `event-board-frontend/src/`
- `EventBoard.Tests/UnitTests/DbInitializerTests.cs`

### Fix

The initial administrator password must come from runtime configuration and
fresh-database startup fails closed when it is absent. Sample users receive
random unknown passwords unless an explicit local demo password is configured.
Tracked environment examples contain blank placeholders only. Authentication
logs no longer include emails, tokens, or raw exception messages. Built-in
weather client URI logging is disabled, and browser logs no longer receive
Axios error objects.

### Verification

- `InitializeAsync_SeedsRequiredAdminOnce_WhenCategoriesAlreadyExist` verifies
  a runtime-supplied password is used.
- `InitializeAsync_WithoutConfiguredAdminPassword_FailsClosed` verifies a
  fresh administrator cannot be created with a repository credential.
- Existing response tests verify secrets are absent from API DTOs.
- A tracked-file credential scan was repeated after the changes.

Commit hash: 6535ed8

## 5. IDOR

### Evidence found

- `/api/users/me/*` derives its user ID from the authenticated name-identifier
  claim and filters both events and RSVPs by that ID.
- RSVP reads and writes combine the route event ID with the authenticated user
  claim; no client user ID is accepted.
- Event creation derives `OrganizerId` from the authenticated claim.
- Event update, delete, and image upload are explicit administrator overrides.
- No user booking endpoint remains; RSVP is the active resource.

### Files changed

- `EventBoard.Tests/IntegrationTests/ProductionSecurityHardeningTests.cs`

### Fix

No vulnerable ownership lookup was found. Existing claim-derived ownership
controls were retained and additional denial coverage was added.

### Verification

- `RsvpLookup_CannotReadAnotherUsersResponseByChangingClientInput` verifies
  that a changed `userId` query value cannot expose another user's RSVP.
- Existing tests verify client-supplied RSVP and organizer IDs are ignored and
  dashboard results are isolated by authenticated identity.

Commit hash: 6535ed8

## 6. Security Misconfiguration

### Evidence found

- Swagger was already gated to Development.
- Authentication runs before authorization, HTTPS redirection remains enabled,
  and CORS stays restricted to the configured React development origin.
- Production had no explicit exception handler/ProblemDetails policy.

### Files changed

- `backend/Program.cs`
- `EventBoard.Tests/IntegrationTests/ProductionSecurityHardeningTests.cs`

### Fix

Non-Development environments now use the framework exception handler and
generic ProblemDetails responses. Exception type, stack trace, and exception
detail are not returned to the caller. Server startup failures remain
server-side log events.

### Verification

- `ProductionUnhandledException_ReturnsGenericProblemDetails` runs the
  application in Production, forces an internal failure, and verifies a generic
  500 `application/problem+json` response without exception detail, type, or
  stack data.

Commit hash: 6535ed8

## Gate verification

- `dotnet build backend/EventBoard.Api.csproj --no-restore`: passed, 0 warnings,
  0 errors.
- `dotnet test EventBoard.Tests/EventBoard.Tests.csproj`: passed, 104 tests,
  0 failed, 0 skipped. Four pre-existing nullable warnings remain in legacy
  tests.
- `npm run test:security --prefix event-board-frontend`: passed, 1 test.
- `npm run build --prefix event-board-frontend`: passed, 111 modules
  transformed.
- `docker compose config --quiet`: passed without printing resolved
  configuration or secret values.
- `git diff --check`: passed.

An extra `npm run lint --prefix event-board-frontend` check reports seven
pre-existing React hook/fast-refresh errors outside this security patch. The
two unused-catch issues introduced while sanitizing logs were corrected.

## Remaining manual verification

- Exercise the LINQ RSVP report against the SQL Server Compose service to
  confirm provider translation and query-plan behavior with production-scale
  data; automated integration tests use EF Core InMemory.
- Supply and rotate `SEED_ADMIN_PASSWORD` through the deployment secret store
  before initializing a fresh database. Existing deployed seed-account
  password hashes are not automatically rotated by this patch.
- Consider moving access tokens out of browser `localStorage` in a later auth
  design change. This patch preserves reload behavior and prevents known HTML
  execution paths, but memory-only tokens or a BFF pattern would reduce impact
  if a future script injection occurs.
- Add a restrictive Content Security Policy after the current inline style
  usage is refactored or nonce/hash handling is designed.
- Run dependency vulnerability scanning where the NuGet/npm advisory feeds are
  available; the restricted sandbox could not query the NuGet vulnerability
  endpoint during one restore attempt.
