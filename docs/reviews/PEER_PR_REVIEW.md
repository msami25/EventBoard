# Peer PR Review: Security and Performance Audit

## Pull request

| Field | Value |
|---|---|
| Title | Security & performance audit: 7 fixes, 23Ã— faster event list, Serilog + health checks |
| Author | `ahad124` |
| URL | [PR #1](https://github.com/ahad124/event-board-debug-exercise/pull/1) |
| Base / head | `main` (`ec09a757â€¦`) â† `security-performance-audit` |
| Reviewed commit | `6e3cdb2d20a722fceecec69983c97cca4bb74a4e` |
| State observed | Open, non-draft, mergeable; no commit status checks were reported by GitHub |

## Overall summary and recommendation

The PR addresses a real privilege-escalation path in public registration and
adds useful security headers, bounded list queries, grouped statistics,
structured console logging, health endpoints, tests, and detailed audit
documentation. The direction is good, but the current patch is not safe to
merge as presented. The production signing-key guard is bypassed by the
existing committed Compose fallback, proxied clients share one authentication
rate-limit partition, default pagination hides events from the unchanged UI,
and the headline benchmark compares different response sizes rather than
equivalent work.

**Final recommendation: Request Changes.**

## Positive observations

- `EventBoard.Api/Controllers/AuthController.cs:38-44` removes the public role
  input and calls registration without a caller-selected role. The new
  integration test confirms an extra `role: "Admin"` JSON property is ignored.
- `EventBoard.Api/Program.cs:19-28` removes the Kestrel server header and routes
  framework logging through structured Serilog JSON.
- `EventBoard.Api/Controllers/ReportsController.cs` (changed hunk
  `@@ -74,15 +74,25`) replaces four booking-count queries with one grouped
  query while preserving zero values for missing statuses.
- `EventBoard.Api/Repositories/EventRepository.cs:28-40` bounds event
  materialization to a page and uses `AsNoTracking`.
- Tests cover registration role handling, response headers, health endpoints,
  update behavior after `AsNoTracking`, and basic 429 behavior.
- Documentation explicitly discloses that the benchmark uses EF InMemory and
  that dotTrace was not actually run.

## Findings

### Blocker

#### B1. The production JWT fail-fast check accepts a committed, publicly known fallback

- **File/line:** `EventBoard.Api/Program.cs:69-76` (changed); supporting runtime
  configuration at `docker-compose.yml:34`.
- **Evidence:** The new guard rejects only an absent or shorter-than-32-byte
  `Jwt:Key`. Compose supplies
  `${JWT_KEY:-ThisIsADevelopmentSecretKeyThatIsAtLeast32BytesLong!}` in the
  Production environment. If `JWT_KEY` is omitted, the known fallback satisfies
  the new length check and the API starts. The same value is committed in
  `EventBoard.Api/appsettings.json:6`.
- **Impact:** Anyone who knows the repository can mint valid administrator JWTs
  against a deployment started without an explicit secret. This contradicts
  the PR's fail-closed and â€œkey from envâ€ claims.
- **Concrete fix:** Remove the Compose fallback and committed signing value,
  require `JWT_KEY` with Compose's required-variable syntax, keep only an
  untracked user-secret development path, and add a Production startup test
  proving missing/default keys fail. Prefer strength/rotation guidance beyond a
  length-only check.

### Major

#### M1. The auth limiter partitions on the reverse proxy, not the originating client

- **File/line:** `EventBoard.Api/Program.cs:99-113`, especially line 105
  (changed), and `EventBoard.Api/Controllers/AuthController.cs:11`.
- **Evidence:** The partition key is `Connection.RemoteIpAddress`, but the app
  does not register or invoke forwarded-header middleware. The checked-in Nginx
  proxy sends `X-Forwarded-For`; ASP.NET Core will not use it here. Normal UI
  requests therefore arrive from the proxy address and share the same five
  requests per 30 seconds across both login and registration.
- **Impact:** A few requests from one user can throttle every proxied user, and
  an attacker can deny authentication for the whole site. Direct and proxied
  behavior also differ.
- **Concrete fix:** Configure `ForwardedHeadersOptions` with explicit trusted
  proxies/networks and call `UseForwardedHeaders()` before rate limiting. Decide
  separate login/register policies and partition keys, then test two client IPs,
  shared proxy behavior, window reset, and trusted-header spoofing.

#### M2. Default pagination is not frontend-compatible and makes events disappear

- **File/line:** `EventBoard.Api/Controllers/EventsController.cs:39-53`
  (changed).
- **Evidence:** A parameterless `GET /api/events` now returns only 20 records.
  The unchanged `event-board-frontend/src/components/EventList.jsx` calls that
  URL once, reads only `response.data`, and has no next-page/load-more control
  or pagination-header handling. Keeping the array shape does not preserve the
  previous â€œall eventsâ€ behavior.
- **Impact:** Users cannot discover events after the first page, while the PR
  and audit call the change frontend-compatible. Ordering by descending date
  can make which events disappear especially surprising.
- **Concrete fix:** Implement and test frontend pagination/infinite loading in
  the same change, or version/introduce a paged endpoint while preserving the
  legacy contract temporarily. Define stable ordering with an ID tie-breaker.
  Return 400 for invalid page values instead of silently replacing them, and
  guard skip arithmetic.

#### M3. The â€œ23Ã— fasterâ€ benchmark compares different workloads and can pass on errors

- **File/line:** `EventBoard.Api.Tests/PerfBenchmarks.cs:34-52` and
  `SECURITY-PERFORMANCE-AUDIT.md:91-110` (added).
- **Evidence:** The before call returns and serializes the full seeded list
  (roughly 500 events and bookings), while the after call to the same URL uses
  the new default and returns 20. Thus response size and API semantics differ.
  `TimeAsync` reads any response body but never requires a success status, and
  the only assertion is `Avg >= 0`. Results use the EF InMemory provider and
  committed artifacts lack machine/build/commit metadata sufficient to control
  run-to-run variance.
- **Impact:** The headline speedup cannot be attributed to the claimed query
  optimization and may mask HTTP failures. It is not a reliable SQL Server
  performance or regression result.
- **Concrete fix:** Compare equivalent page sizes and response payloads on
  pinned before/after commits; assert status, content count, and expected DTOs;
  isolate seeding from measurement; run against SQL Server with release builds;
  record hardware/runtime/commit/configuration and multiple independent runs.
  Present InMemory timings only as a micro-harness, not evidence that SQL Server
  gains are larger.

#### M4. The implementation is not an EF projection despite the documented claim

- **File/line:** `EventBoard.Api/Repositories/EventRepository.cs:28-40`
  (changed), especially line 39; claim at
  `SECURITY-PERFORMANCE-AUDIT.md:99-103`.
- **Evidence:** `GetPagedAsync` materializes full `Event`, `Category`,
  `Organizer`, and every `Booking` entity for the page via `Include`; the
  controller maps DTOs afterward. No `Select` projection or grouped RSVP count
  appears in the changed query.
- **Impact:** Large-attendance events still transfer and materialize all
  bookings, causing avoidable memory, SQL row multiplication, and latency. The
  audit overstates the implemented optimization.
- **Concrete fix:** Project directly to the response DTO (or a repository
  read-model) and compute status counts in SQL. Inspect generated SQL/query
  plans and add a high-booking-count test. Until implemented, change the report
  from â€œpagination + projectionâ€ to â€œpagination with eager loading.â€

#### M5. The public readiness response exposes internal dependency details

- **File/line:** `EventBoard.Api/Program.cs:198` and `Program.cs:232-245`
  (changed).
- **Evidence:** The unauthenticated `/health` response returns total duration
  and each check's name, status, and description, including the explicit
  `database` dependency. The API is host-published on port 8080.
- **Impact:** External callers can fingerprint dependencies and monitor internal
  outage state/latency. Future check descriptions may disclose more operational
  detail.
- **Concrete fix:** Return only a generic status on public liveness/readiness
  probes. Put detailed dependency output behind authentication or an
  internal-only management listener/network policy, sanitize descriptions, and
  test both failure and disclosure behavior.

### Minor

#### m1. New async database and HTTP paths do not propagate cancellation

- **File/line:** `EventBoard.Api/Controllers/EventsController.cs:39-47`,
  `EventBoard.Api/Repositories/EventRepository.cs:28-40`, and
  `EventBoard.Api/Controllers/ReportsController.cs` changed hunk
  `@@ -74,15 +74,25`.
- **Evidence:** The new action/repository signatures have no
  `CancellationToken`; `CountAsync`, `ToListAsync`, and the health response
  writer therefore do not receive `HttpContext.RequestAborted`.
- **Impact:** Work can continue after clients disconnect or requests time out,
  wasting database/CPU capacity under load.
- **Concrete fix:** Accept a cancellation token in controllers, pass it through
  repository/service interfaces, and supply it to EF Core and response-writing
  async calls. Add a cancellation-focused test at the appropriate layer.

#### m2. The rate-limit test does not verify the behavior its comment promises

- **File/line:** `EventBoard.Api.Tests/RateLimitIntegrationTests.cs:28-41`
  (added).
- **Evidence:** The test comment says the first three attempts are processed,
  but the assertion only checks that at least one of six responses is 429. It
  does not verify processed statuses, exact transition, partition isolation,
  reset behavior, or headers.
- **Impact:** Incorrect policy wiring or an early/global 429 can still pass, and
  the proxy partition defect is undetected.
- **Concrete fix:** Assert the exact status sequence and add independent-client,
  forwarded-proxy, policy-scope, and window-reset cases using a controllable
  time provider where feasible.

### Suggestion

#### S1. Avoid installing a general-purpose client only for the container probe

- **File/line:** `EventBoard.Api/Dockerfile:20-23` (changed).
- **Evidence:** The runtime image runs `apt-get update` and installs `curl`
  solely for the Compose health check.
- **Impact:** This adds image size, packages/CVEs, build-network variability, and
  another patching responsibility.
- **Concrete fix:** Prefer an already-available minimal probe, a small pinned
  health-check binary/stage, or orchestrator-native HTTP probing. If curl is
  retained, pin and scan the resulting image and document the trade-off.

## GitHub-ready review comments

These five inline comments were posted to PR #1 as a non-blocking **Comment** review on 2026-07-28.

1. **On `EventBoard.Api/Program.cs:69`:**

   > Could we make the Production key truly required? The new length check is
   > bypassed by `docker-compose.yml`, which supplies the committed 32+ byte
   > fallback when `JWT_KEY` is missing. That lets a Production container start
   > with a signing key known to anyone reading the repo. Please remove the
   > fallback/committed key and add a startup test showing a missing key fails.

2. **On `EventBoard.Api/Program.cs:105`:**

   > This partitions on `RemoteIpAddress`, but normal browser traffic comes
   > through the checked-in Nginx proxy and the app does not process trusted
   > forwarded headers. All users will therefore share the proxy's five-request
   > bucket, allowing site-wide auth throttling. Please configure trusted
   > proxies plus `UseForwardedHeaders()` before the limiter and test two
   > originating client IPs through the proxy.

3. **On `EventBoard.Api/Controllers/EventsController.cs:39`:**

   > Keeping an array body preserves the JSON shape, but not the existing
   > behavior: the unchanged EventList fetches `/api/events` once and ignores
   > the pagination headers, so every event after the first 20 becomes
   > unreachable. Could this PR add UI pagination/load-more (with a stable
   > ordering tie-breaker), or preserve/version the old contract until the
   > client is ready?

4. **On `EventBoard.Api.Tests/PerfBenchmarks.cs:41`:**

   > The before request serializes roughly 500 events, while the after request
   > now returns the default page of 20. That makes the 23Ã— number a comparison
   > of different payloads/semantics. Please benchmark equivalent result sets,
   > assert successful/correct responses, and run the database-sensitive case
   > against SQL Server before making the headline claim.

5. **On `EventBoard.Api/Repositories/EventRepository.cs:39`:**

   > The audit calls this a projection, but the query still includes and
   > materializes every Booking for each event, then maps in the controller.
   > For high-attendance events, could we project directly to the DTO/read model
   > and calculate RSVP counts in SQL? Otherwise the documentation should call
   > this pagination with eager loading rather than projection.

## Verification performed and limitations

- Read PR metadata, description, base/head SHAs, all 23 changed filenames, and
  every per-file patch at reviewed commit `6e3cdb2â€¦`.
- Inspected the complete head versions of `Program.cs`, authentication,
  event-list/repository, settings, Compose, Nginx proxy, and frontend event-list
  paths needed to validate cross-file claims.
- Reviewed added/changed tests, project packages, Dockerfile, health checks,
  CORS/JWT/Swagger configuration, benchmark artifacts/guidance, audit checklist,
  audit report, and Loom scripts.
- Confirmed GitHub reported no commit status checks for the reviewed head.
- This was a read-only remote review. The peer branch was not checked out, and
  its build, tests, Docker stack, benchmark, generated SQL, or runtime security
  behavior were not independently executed. Reported â€œ34 passingâ€ and timing
  values are therefore author claims, not reviewer-reproduced evidence.
- GitHub submission action: **Comment** (practice exercise). The technical recommendation remains **Request Changes before merge**.

## Final recommendation

**Request Changes** before merge. Resolve B1 and M1â€“M3 at minimum, correct the
projection/performance claims, restrict health detail, and strengthen targeted
tests. Re-review the resulting commit and reproduce security, compatibility,
SQL Server, and benchmark behavior in CI or a controlled environment.

