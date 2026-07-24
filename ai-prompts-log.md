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

