# AI Prompts Log

## Phase 1: Security Hardening

Date: 2026-07-24

### Prompt

> We are completing a 6-hour Production Readiness Gate Assessment for
> EventBoard.
>
> Current branch: `feature/production-readiness-gate`
>
> Current baseline:
>
> - Docker Compose runs React frontend, ASP.NET Core .NET 8 API, and SQL Server.
> - `http://localhost:8080/api/Events` returns HTTP 200.
> - 88 tests pass, 0 fail.
> - Preserve all existing behaviour.
>
> Perform Phase 1: Security Hardening.
>
> First inspect the entire relevant codebase before editing:
>
> - `backend/`
> - `event-board-frontend/`
> - `EventBoard.Tests/`
> - `docker-compose.yml`
> - Dockerfiles, configuration files, `.gitignore`, and environment examples
>
> Audit and properly address these six findings:
>
> 1. SQL Injection: find raw SQL and unsafe query construction; use EF Core
>    LINQ or parameterized commands without removing reporting.
> 2. XSS: inspect all user-generated event rendering, retain escaped text, and
>    prevent script/HTML execution without unnecessary double-encoding.
> 3. Missing Authentication and Authorization: secure admin endpoints with the
>    Admin role and verify 401/403 behavior.
> 4. Sensitive Data Exposure: remove source-controlled credentials, use runtime
>    configuration and safe placeholders, and prevent sensitive logging.
> 5. IDOR: derive current-user identity from claims and enforce ownership for
>    user resources, with only explicit administrator overrides.
> 6. Security Misconfiguration: hide production exceptions and stack traces,
>    gate development middleware/Swagger, and return safe errors while logging
>    server-side.
>
> Make the smallest maintainable changes, add relevant security tests, run the
> backend build/tests and frontend production build, validate Compose without
> exposing secrets, create `security-fixes.md`, update the AI prompt log, do not
> commit or push, and report findings, existing protections, changed files,
> validation results, and remaining risks with concrete code/test evidence.

### Review disposition

- Accepted: replace the remaining report `SqlCommand` with EF Core LINQ; remove
  reusable seed passwords; sanitize authentication, browser, and weather-client
  logging; add a production exception handler; add broad 401/403, SQL-like
  input, XSS rendering, IDOR, and production-error tests.
- Adjusted: no missing admin authorization attribute or unsafe concatenated SQL
  was found, so existing correct controls were preserved and strengthened with
  regression tests instead of rewritten.
- Rejected: HTML-encoding event data before persistence. React already escapes
  JSX text, and pre-encoding would corrupt display data and cause
  double-encoding.

## Phase 2: Monitoring Dashboard and Runbook

Date: 2026-07-24

### Prompt

> Continue the EventBoard Production Readiness Gate Assessment on branch
> `feature/production-readiness-gate`.
>
> Phase 1 is committed and verified. Perform Phase 2: Monitoring Dashboard and
> Runbook.
>
> Inspect `docker-compose.yml`, the backend project and startup/configuration,
> existing Serilog configuration, middleware, health checks, logging,
> documentation, and `ai-prompts-log.md`. Do not remove or weaken Phase 1
> security controls.
>
> Part A: add Seq using the official Datalust Docker image, local dashboard
> port 5341, EULA configuration, persistent named storage, explicit
> local-development security posture, internal Docker ingestion URL, and
> non-fragile dependencies. Configure the existing logging pipeline with a
> compatible Seq sink, preserve Console behavior during Seq outages, enrich
> application/environment context, and never log credentials, tokens, API
> keys, connection strings, authorization headers, cookies, or request bodies.
> Add one structured completion event per request with method, path, status,
> elapsed time, and request/correlation ID; safely enrich logs, suppress health
> noise, and emit a meaningful custom application event without personal or
> secret data.
>
> Verify backend build/tests and any required frontend build, validate and
> rebuild Compose, confirm frontend/API/SQL Server/Seq health and Seq dashboard
> reachability, generate `/api/Events` traffic, and prove in Seq that events
> contain method, path, status, duration, application, environment, and
> correlation/request ID. Do not claim event flow without concrete evidence.
>
> Part B: create one root `runbook.md` containing exactly these incidents:
> Misconfigured Environment Variable, File Upload Failure, and Slow Endpoint.
> For each include description, impact, symptoms, emitted Seq properties and
> valid queries, causes, step-by-step investigation, exact Windows PowerShell
> and Compose commands, resolution, recovery/verification, escalation/rollback,
> and prevention. Cover SQL configuration/database failure, upload 413 and file
> validation, and endpoint timing/EF Core/N+1/eager-loading/indexing with a
> target under 500500 ms. Use no real secrets and assume no prior repository
> knowledge.
>
> Part C: append the Phase 2 prompt and critical analysis to the AI evidence.
> Do not commit or push. Report exact changed files, architecture, dashboard
> URL, concrete event-flow evidence, build/tests, runbook contents, and
> remaining checks/risks.

### Review disposition

- Accepted: one Serilog provider for existing `ILogger<T>` calls, independent
  Console and Seq sinks, official persistent Seq service, structured request
  completion logging, application/environment/request enrichment, database
  health endpoint, health-noise suppression, a non-personal event-creation
  event, real Seq ingestion verification, and a three-incident operator
  runbook.
- Adjusted: the repository had no existing Serilog setup to reuse, so the
  default provider chain was replaced with one Serilog pipeline rather than
  adding a competing pipeline. Seq is deliberately not an API startup
  dependency because Console logging and the application must remain available
  during a monitoring outage. The operational slow-request threshold is 500 ms,
  which is stricter than the stated 500500 ms ceiling.
- Rejected: logging request/response bodies, headers, cookies, identities, full
  connection strings, or EF parameter values. These would conflict with Phase
  1 sensitive-data controls and are unnecessary for the requested diagnosis.
  Also rejected requiring Seq authentication credentials in tracked local
  Compose; local no-auth is explicit, while production authentication and API
  keys are documented as mandatory.
