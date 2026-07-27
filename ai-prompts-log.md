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

## Phase 3: Live-Site Incident Simulation and Resolution

Date: 2026-07-24

### Prompt

> Continue the EventBoard Production Readiness Gate Assessment on branch:
> feature/production-readiness-gate
>
> Phase 1 security hardening and Phase 2 Seq monitoring/runbook are complete.
>
> Perform Phase 3: Live-Site Incident Simulation and Resolution.
>
> Important operating rules:
> - Work only in the current assessment branch.
> - Inspect the existing implementation before editing.
> - Use the real Docker Compose environment: React frontend, ASP.NET Core API, SQL Server, and Seq.
> - Treat both incidents as controlled local production simulations.
> - Introduce each incident temporarily, reproduce it, collect real evidence, diagnose it, fix it, and verify recovery.
> - Handle incidents sequentially: complete Incident A before introducing Incident B.
> - Do not run both failure simulations simultaneously.
> - Do not push a broken state.
> - Do not leave invalid configuration, artificial delays, N+1 queries, test data, debugging flags, sensitive EF logging, or temporary override files active in the final application.
> - Do not expose passwords, connection strings, JWTs, API keys, cookies, authorization headers, or other secrets in terminal output, Seq, documentation, or Git.
> - Do not fabricate timings, Seq events, timestamps, errors, or verification results.
> - Do not commit or push. Report the proposed commit breakdown at the end.
>
> Record:
> - Date: 2026-07-24
> - Incident Commander: Muhammad Samiullah
> - Local timezone: Asia/Karachi
>
> Before introducing incidents, establish a healthy baseline:
> - Run docker compose ps.
> - Confirm all four services are healthy/running.
> - Confirm http://localhost:8080 and http://localhost:8080/api/Events respond successfully.
> - Confirm http://localhost:5341 opens.
> - Record baseline request timings.
> - Run backend tests.
> - Confirm the working tree is clean.
> - Use the existing Seq request properties and correlation/request identifiers from Phase 2.
>
> ==================================================
> INCIDENT A  MISCONFIGURED ENVIRONMENT VARIABLE
> ==================================================
>
> Scenario:
> A critical environment variable is set to an invalid value. The API process should start, but one or more database-backed endpoints should return HTTP 500. The failure must appear in Seq.
>
> 1. Inspect the current configuration and startup path.
> - Identify the actual environment-variable name used for the SQL Server connection.
> - Determine whether database initialization/migrations would cause the API process to exit before it can serve requests.
> - Choose the smallest controlled simulation that allows the process to remain running while a database-backed request fails.
> - Prefer a temporary Docker Compose override or another isolated local mechanism.
> - Do not edit or commit the real .env file.
> - Do not print the resolved connection string.
> - Ensure the invalid database cannot be silently created automatically.
> - If the current startup architecture makes the exact effect impossible, explain why and implement the smallest simulation-only approach that produces the required process running, endpoint returns 500 behaviour without weakening final production startup checks.
>
> 2. Trigger the incident.
> - Set the selected critical runtime configuration to a deliberately invalid non-secret value.
> - Recreate only the affected API container where practical.
> - Confirm the API process/container starts.
> - Call a database-backed endpoint.
> - Capture the HTTP 500 response without exposing internal stack traces to the client.
> - Record the start, detection, diagnosis, mitigation, and recovery timestamps.
>
> 3. Detect and diagnose using Seq.
> - Locate the failed request in Seq.
> - Record the exact Seq query used.
> - Correlate the request-completion event with the server-side exception using the request/correlation ID.
> - Record safe evidence:
>   method, path, status code, elapsed time, exception type, application, environment, and correlation ID.
> - Do not copy the full connection string or secret-bearing exception content into documentation.
> - Clearly identify the invalid configuration as the root cause.
>
> 4. Fix and recover.
> - Restore the correct configuration from the normal local environment without displaying its value.
> - Remove or deactivate the temporary override.
> - Recreate the API container.
> - Confirm the previously failing endpoint returns a successful status.
> - Confirm new successful request logs appear in Seq.
> - Confirm no stack trace or detailed connection information is returned to the browser.
> - Run a short smoke test.
>
> 5. Preserve useful evidence.
> - Document the trigger mechanism and recovery commands.
> - Keep the final default docker compose up configuration healthy.
> - Do not leave the invalid configuration active.
> - Do not commit a secret or a broken default configuration.
>
> Create:
> postmortem-incident-a.md
>
> It must be approximately one page and include:
> - Title
> - Date
> - Incident Commander
> - Severity and user impact
> - Summary
> - Timeline with real timestamps
> - Detection
> - Seq queries and safe evidence
> - Root cause
> - Contributing factors
> - Resolution and recovery
> - Verification
> - Lessons learned
> - Preventive measures
> - AI assistance and human validation
>
> ==================================================
> INCIDENT B  SLOW DETAILED EVENTS ENDPOINT
> ==================================================
>
> Scenario:
> A new detailed event-listing feature performs extensive filtering and related-data loading. Its endpoint takes more than three seconds because of an N+1 query pattern or a proven missing-index/query-design problem. Users report timeouts.
>
> 1. Inspect the existing event-listing implementation.
> - Identify existing event, category, organizer, RSVP, and filtering queries.
> - Do not damage the normal event-listing endpoint unnecessarily.
> - Introduce or use a clearly defined detailed event-listing endpoint that represents the new feature.
> - The final optimized endpoint must remain useful and supported.
> - Define a typical-load dataset and filters.
> - Reuse safe existing data or create controlled test/load data that can be identified and removed.
> - Do not use production secrets or personal data.
>
> 2. Temporarily introduce the performance incident.
> - Implement an actual inefficient data-access pattern such as querying related records separately inside a loop.
> - Demonstrate the N+1 behaviour through EF Core command logs or SQL Server profiling evidence.
> - Keep EnableSensitiveDataLogging disabled.
> - Temporarily enable only the minimum EF Core command logging needed for diagnosis.
> - Measure the endpoint using the real SQL Server container.
> - Generate several requests rather than relying on one measurement.
> - Record request count, dataset size, query count if observable, and response times.
> - Confirm the incident exceeds three seconds under the defined simulated typical load.
>
> If a local SQL Server is too fast for a realistic N+1 query to exceed three seconds:
> - First increase the controlled dataset to a reasonable documented size.
> - If it still does not exceed three seconds, use a clearly isolated simulation-only database-latency mechanism to represent production network latency per query.
> - The latency mechanism must be disabled and removed from the final implementation.
> - Do not misrepresent artificial latency as natural SQL execution time.
> - The underlying inefficient N+1 query must still be real.
>
> 3. Detect using Serilog and Seq.
> - Use the Phase 2 structured request-time logging.
> - Find the slow request using Elapsed, RequestPath, StatusCode, and correlation/request ID.
> - Record the exact Seq query used.
> - Show safe evidence that the endpoint exceeded 3000 ms.
> - Correlate the request log with EF Core database command activity where possible.
>
> 4. Diagnose the bottleneck.
> - Use EF Core command logs or SQL Server profiling.
> - Count or estimate how many SQL commands execute for one request.
> - Identify the precise loop, navigation load, projection, filter, sort, or missing index responsible.
> - Distinguish evidence from assumptions.
> - Do not add an index unless the query shape or execution evidence supports it.
>
> 5. Optimize.
> Apply the smallest justified production-quality fix, such as:
> - server-side filtering,
> - AsNoTracking for read-only queries,
> - projection to a response DTO,
> - eager loading where appropriate,
> - eliminating queries inside loops,
> - pagination,
> - compiled query or caching only if justified,
> - an EF Core migration for a proven useful index.
>
> Do not:
> - load the entire table before filtering,
> - expose EF entities unnecessarily,
> - cache user-specific or authorization-sensitive data incorrectly,
> - return unbounded results,
> - hide the issue with a permanent artificial delay,
> - weaken authorization or ownership checks.
>
> 6. Verify performance.
> - Disable temporary diagnostic verbosity and simulation latency.
> - Remove controlled load data if it should not remain.
> - Rebuild/recreate the affected container.
> - Warm up the endpoint before measuring.
> - Run multiple measurements against the real Docker/SQL Server environment.
> - Record individual timings plus median and slowest result.
> - Confirm typical response time is below 500 ms.
> - Confirm the optimized endpoint returns correct data.
> - Compare query count and timing before versus after.
> - Confirm request timing appears in Seq.
> - Run regression tests and add focused performance/query-shape tests where practical.
>
> Create:
> postmortem-incident-b.md
>
> It must be approximately one page and include:
> - Title
> - Date
> - Incident Commander
> - Severity and user impact
> - Summary
> - Timeline with real timestamps
> - Detection
> - Seq query and timing evidence
> - Root cause
> - Contributing factors
> - Resolution and recovery
> - Before/after measurements
> - Verification
> - Lessons learned
> - Preventive measures
> - AI assistance and human validation
>
> ==================================================
> AI EVIDENCE
> ==================================================
>
> Append this entire Phase 3 prompt to ai-prompts-log.md.
>
> Add a critical-analysis section describing:
> - AI recommendations accepted,
> - recommendations adjusted for EventBoard,
> - recommendations rejected,
> - how all claims were manually verified.
>
> Do not overwrite the Phase 1 or Phase 2 prompt history.
>
> ==================================================
> FINAL VERIFICATION
> ==================================================
>
> After both incidents are resolved:
>
> - Run dotnet build in Release.
> - Run all backend tests.
> - Run focused tests for the optimized endpoint.
> - Run the frontend production build if frontend code changed.
> - Run docker compose config --quiet without displaying secrets.
> - Run docker compose up -d --build.
> - Confirm frontend, API, SQL Server, and Seq are running.
> - Confirm public event listing works.
> - Confirm the detailed event endpoint is under 500 ms for the documented typical load.
> - Confirm no expected endpoint returns HTTP 500.
> - Confirm admin authorization still produces 401/403 correctly.
> - Confirm Seq receives successful request logs with timing and correlation information.
> - Run git diff --check.
> - Confirm no temporary override, diagnostic verbosity, artificial delay, invalid variable, test secret, or sensitive log setting remains active.
>
> At the end report:
> 1. Healthy baseline evidence
> 2. How Incident A was introduced
> 3. Incident A HTTP and Seq evidence
> 4. Incident A root cause and recovery
> 5. How Incident B was introduced
> 6. Incident B query and timing evidence
> 7. Exact optimization applied
> 8. Before/after measurements
> 9. Exact files changed
> 10. Build and test results
> 11. Docker and Seq verification
> 12. Remaining risks or manual checks
> 13. Proposed commit breakdown
>
> Do not claim either incident was reproduced or resolved without concrete measured evidence.

### Critical analysis

- Accepted: establish a clean healthy baseline; simulate incidents sequentially;
  isolate the invalid SQL configuration in a temporary Compose override; use
  request IDs to correlate safe Seq evidence; reproduce a real N+1 pattern;
  create identifiable non-personal load data; optimize with server-side
  filtering, `AsNoTracking`, DTO projection, and bounded pagination; add focused
  endpoint tests; and remove every simulation artifact before final verification.
- Adjusted for EventBoard: startup migrations intentionally fail fast, so Incident
  A temporarily disabled database initialization only in the isolated override
  to preserve a running API process. Incident B first used the production maximum
  page size, then temporarily expanded the bounded simulation page to the complete
  reasonable 400-row dataset. This produced a real 3.138-second N+1 request without
  artificial latency. Final pagination was restored to a 200-item maximum.
- Rejected: permanent artificial delay, caching, compiled queries, an unproven
  database index, loading entire tables before filtering, exposing EF entities,
  leaving EF command logs at Information, logging sensitive parameters, or
  weakening normal database startup checks. Evidence showed round-trip
  amplification, not a proven missing-index problem.
- Manual verification: the branch and clean baseline were checked with Git;
  all four services and endpoints were exercised in Docker; backend tests were
  run; HTTP status/timing/header evidence came from real requests; Seq queries
  returned the recorded request properties, exception type, and command counts;
  SQL counts verified creation and deletion of exactly 400 controlled rows; the
  optimized response was checked for filter correctness; and final build, test,
  Compose, authorization, Seq, performance, and repository outputs were inspected
  directly. No unmeasured value is reported as fact. Final human sign-off remains
  the Incident Commander's responsibility before commit.

## Phase 4 Corrective Action: Admin Event Update Workflow

### Prompt

> Continue on branch feature/production-readiness-gate.
>
> During the Phase 4 manual smoke test, we found that the Admin Events page supports viewing, image upload, and deletion, but has no Edit/Update action. The assessment requires full CRUD from the user perspective.
>
> Implement the smallest maintainable frontend fix.
>
> Inspect before editing:
> - event-board-frontend/src/pages/admin/AdminEvents.jsx
> - frontend API/axios configuration and authentication handling
> - backend/Controllers/EventsController.cs
> - the actual event update DTO and PUT route
> - existing category/event-loading patterns
> - ai-prompts-log.md
>
> Requirements:
> 1. Add a clearly visible Edit button beside Delete for every event.
> 2. Clicking Edit must open an accessible modal or inline form.
> 3. Prefill fields using the selected events current values.
> 4. Support editing the fields accepted by the existing backend update contract, such as title, description, date, location, and category where applicable.
> 5. Use the existing authenticated API client and exact backend PUT route.
> 6. Preserve the existing cover image unless the user separately uploads another image.
> 7. Add client-side required-field/date validation.
> 8. Disable duplicate submission while saving.
> 9. On success:
>    - close the editor,
>    - refresh or correctly update the event list,
>    - show the updated values immediately.
> 10. On failure, show a safe user-facing message without logging tokens, headers, or the complete Axios error.
> 11. Preserve Delete and Upload behaviour.
> 12. Do not add new dependencies unless absolutely necessary.
> 13. Do not change the backend unless the existing update contract is genuinely insufficient.
> 14. Run the frontend production build.
> 15. Rebuild the affected Docker service and verify the edit workflow through http://localhost:8080.
> 16. Append this Phase 4 corrective prompt and a short accepted/adjusted/rejected analysis to ai-prompts-log.md.
> 17. Do not commit or push.
>
> At the end report:
> - root cause,
> - exact files changed,
> - update endpoint used,
> - validation and error behaviour,
> - build result,
> - Docker/browser verification still required.

### Corrective analysis

- Accepted: add a visible Edit action, accessible prefilled modal, authenticated
  PUT submission, client validation, duplicate-submit protection, immediate list
  update, safe error messages, production build, and live Docker/browser checks.
- Adjusted: the backend exposes no dedicated update DTO; its existing admin-only
  route accepts the full `Event` entity. The frontend therefore carries forward
  the selected event's `organizerId` and `imagePath` while changing only supported
  scalar fields. This preserves ownership and the cover image without a backend
  rewrite.
- Rejected: a new dependency, a second image-upload path inside the editor,
  logging complete Axios failures, or changing the backend contract without
  evidence that it is insufficient. Existing upload and delete behavior remains
  separate and unchanged.
