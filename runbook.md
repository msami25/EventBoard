# EventBoard Operational Runbook

This runbook assumes Windows PowerShell, Docker Desktop, and commands run from
the repository root on `feature/production-readiness-gate`. The application is
normally available at `http://localhost:8080`, Seq at
`http://localhost:5341`, and API health at
`http://localhost:8080/health`. Never paste passwords, tokens, cookies,
authorization headers, API keys, or complete connection strings into Seq,
terminals being recorded, tickets, or chat.

## 1. Misconfigured Environment Variable

### Incident name and description

The API has an invalid or missing SQL Server database configuration, commonly
because `MSSQL_SA_PASSWORD` differs between services or
`ConnectionStrings__DefaultConnection` points to the wrong host, port,
database, or credentials. On startup, migrations retry and the API may restart;
if connectivity is lost later, database-backed requests can return HTTP 500.

### User-visible impact

- The frontend may remain unavailable because it waits for the API health check.
- Event lists, dashboards, RSVPs, authentication, and administration can fail.
- Users may see a generic ProblemDetails 500 response; Phase 1 prevents stack
  traces and connection details from reaching the browser.

### Symptoms

- `docker compose ps` shows `sqlserver` unhealthy, `api` restarting/unhealthy,
  or `frontend` waiting.
- API Console/Seq events contain database initialization retry/failure messages,
  SQL exceptions, or 500 request completions.
- `/health` returns 503 when the API is running but cannot connect to SQL Server.

### Relevant Seq log properties

`Application`, `Environment`, `SourceContext`, `RequestMethod`, `RequestPath`,
`StatusCode`, `Elapsed`, `RequestId`, `Attempt`, `MaxAttempts`, and
`DelaySeconds`.

### Valid example Seq queries

```text
Application = 'EventBoard.Api' and @Level in ['Error', 'Fatal']
```

```text
Application = 'EventBoard.Api' and StatusCode >= 500
```

```text
Application = 'EventBoard.Api' and RequestId = 'REQUEST-ID-FROM-RESPONSE'
```

```text
Application = 'EventBoard.Api' and SourceContext = 'Microsoft.EntityFrameworkCore.Database.Command'
```

### Likely root causes

- Missing, empty, or mistyped `MSSQL_SA_PASSWORD` in the ignored `.env`.
- SQL Server and API using different password values after partial recreation.
- Connection host set to `localhost` inside the API container instead of
  Compose service name `sqlserver`.
- Invalid database name, SQL Server still starting, exhausted disk, or damaged
  `sqlserver-data` volume.
- A manual environment override superseding the Compose connection string.

### Step-by-step investigation

1. Confirm the current directory and service state:

   ```powershell
   git branch --show-current
   docker compose config --quiet
   docker compose ps
   ```

2. Check SQL Server health and API startup messages without printing resolved
   environment values:

   ```powershell
   docker compose logs --no-color --tail 200 sqlserver
   docker compose logs --no-color --tail 200 api
   ```

3. Check the public and direct health paths:

   ```powershell
   Invoke-WebRequest -UseBasicParsing http://localhost:8080/health
   Invoke-WebRequest -UseBasicParsing http://localhost:8080/api/Events
   ```

4. Verify connectivity from the running API network without displaying the
   connection string:

   ```powershell
   docker compose exec api getent hosts sqlserver
   docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -Q "SELECT 1"
   ```

   Enter the password interactively if prompted. Do not pass it on the command
   line or save it in shell history.

5. In Seq, filter by the request's `X-Request-ID` or the queries above. Confirm
   whether failure occurred during startup migration or an HTTP request.

### Configuration/code resolution

1. Compare `.env` variable names with `.env.example`; do not copy example blanks
   into a running environment.
2. Retrieve the approved values from the secret store and update the ignored
   `.env` locally. Required names are `MSSQL_SA_PASSWORD`,
   `JWT_SECRET_KEY`, and, for a fresh database, `SEED_ADMIN_PASSWORD`.
3. Keep the container connection host as `sqlserver,1433`; never change it to
   `localhost`.
4. Recreate only the affected services:

   ```powershell
   docker compose up -d --force-recreate sqlserver
   docker compose up -d --force-recreate api
   docker compose up -d frontend
   ```

### Recovery and verification steps

```powershell
docker compose ps
Invoke-WebRequest -UseBasicParsing http://localhost:8080/health
1..3 | ForEach-Object {
    Invoke-WebRequest -UseBasicParsing http://localhost:8080/api/Events |
        Select-Object StatusCode, Headers
}
docker compose logs --no-color --since 5m api
```

Verify SQL Server, API, frontend, and Seq remain running; `/health` and
`/api/Events` return 200; new request events in Seq have `StatusCode = 200`;
and no new database retry event appears.

### Escalation or rollback guidance

- Escalate to the database/platform owner if SQL Server remains unhealthy,
  storage is full, credentials cannot be reconciled, or migration errors persist.
- Do not run `docker compose down -v` during incident response: it deletes the
  database, uploads, and Seq history.
- If a configuration deployment introduced the failure, restore the prior
  secret/configuration version and recreate only `api`.
- Restore the named database volume only through the approved backup process.

### Preventive measures

- Validate required variable names with `docker compose config --quiet` in CI.
- Store production settings in a managed secret store with rotation and audit.
- Alert on repeated database initialization attempts, unhealthy API state, and
  `StatusCode >= 500`.
- Test migrations and database connectivity in a production-like environment
  before release.

## 2. File Upload Failure

### Incident name and description

An event image upload fails because the request exceeds a body-size limit
(HTTP 413) or the file fails EventBoard validation for size, MIME type,
extension, or magic-byte signature. Valid uploads are limited to 5 MB raster
images (`.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`); request limits allow only
the small multipart overhead above that file limit.

### User-visible impact

- Event creation or administrator image replacement fails.
- A 413 response indicates proxy/API body limits; a 400 response indicates file
  validation or another request-validation failure.
- Existing events and images remain available.

### Symptoms

- Browser shows an image-size/type validation message or generic upload error.
- Nginx returns 413 before the request reaches ASP.NET Core.
- API returns 400 with a safe validation message.
- Seq contains a request completion event and, for application validation,
  `File validation failed: {ErrorMessage}`.

### Relevant Seq log properties

`Application`, `Environment`, `RequestMethod`, `RequestPath`, `StatusCode`,
`Elapsed`, `RequestId`, `SourceContext`, `ErrorMessage`, `EventId`, and
`ImagePath`. Original filenames, request bodies, authorization headers, and
cookies are intentionally absent.

### Valid example Seq queries

```text
Application = 'EventBoard.Api' and RequestMethod = 'POST' and StatusCode = 413
```

```text
Application = 'EventBoard.Api' and RequestPath like '/api/events%' and StatusCode = 400
```

```text
Application = 'EventBoard.Api' and ErrorMessage is not null
```

```text
Application = 'EventBoard.Api' and RequestId = 'REQUEST-ID-FROM-RESPONSE'
```

### Likely root causes

- File exceeds the 5 MB application limit.
- Entire multipart request exceeds Nginx `client_max_body_size 6m` or ASP.NET
  request/form limits.
- Extension or MIME type is not in the raster-image allowlist.
- MIME type/extension claims an image but the content signature does not match.
- Truncated/empty upload, browser interruption, read-only/full upload volume, or
  API filesystem permission problem.

### Step-by-step investigation

1. Capture the response status and `X-Request-ID` in browser developer tools;
   do not copy authorization or cookie values.
2. Check service state and recent logs:

   ```powershell
   docker compose ps
   docker compose logs --no-color --since 15m frontend
   docker compose logs --no-color --since 15m api
   ```

3. Check the configured limits in source:

   ```powershell
   Select-String -Path event-board-frontend/nginx.conf -Pattern "client_max_body_size"
   Select-String -Path backend/Controllers/EventsController.cs -Pattern "RequestSizeLimit|RequestFormLimits"
   Select-String -Path backend/Utilities/FileValidator.cs -Pattern "MaxFileSizeBytes|AllowedExtensions|AllowedContentTypes"
   ```

4. Inspect a test file locally without uploading its contents to logs:

   ```powershell
   Get-Item -LiteralPath "C:\path\to\test-image.png" |
       Select-Object Name, Length, Extension
   ```

5. Query Seq by `RequestId`. Distinguish:
   - 413 with no API validation event: proxy/Kestrel/form limit.
   - 400 plus `ErrorMessage`: MIME, extension, size, or signature rejection.
   - 500/generic upload failure: storage or unexpected server failure.

### Configuration/code resolution

- For an invalid file, convert/export it to a supported raster format and keep
  it at or below 5 MB. Never bypass signature validation.
- Keep the frontend, Nginx, ASP.NET request, and `FileValidator` limits aligned.
  If product requirements change, update all layers together and add tests;
  do not raise only the proxy limit.
- For storage failure, inspect the mounted path and permissions:

  ```powershell
  docker compose exec api sh -lc "id && ls -ld /app/wwwroot/uploads && df -h /app/wwwroot/uploads"
  docker volume inspect eventboard_event-uploads
  ```

- Rebuild affected containers after an approved code/configuration change:

  ```powershell
  docker compose build api frontend
  docker compose up -d --no-deps --force-recreate api frontend
  ```

### Recovery and verification steps

1. Retry with a known-good raster image below 5 MB through the normal UI.
2. Confirm a 200 image-replacement response or 201 event-creation response.
3. Verify the returned URL begins with `/uploads/` and loads through the
   frontend proxy.
4. Query Seq:

   ```text
   Application = 'EventBoard.Api' and RequestId = 'REQUEST-ID-FROM-RESPONSE'
   ```

5. Confirm the completion event has the expected status and that no secret,
   request body, original filename, authorization header, or cookie is present.

### Escalation or rollback guidance

- Escalate to the application owner when a valid supported image fails
  signature validation or the three size-limit layers disagree.
- Escalate to platform/storage owners for full volumes, permission changes, or
  persistent filesystem errors.
- Roll back a size-limit change if it increases memory/DoS exposure or causes
  proxy/API disagreement. Preserve Phase 1 file validation.

### Preventive measures

- Keep unit/integration coverage for oversize, MIME, extension, signature, and
  path traversal cases.
- Display client-side size/type guidance, while treating server validation as
  authoritative.
- Alert on sustained 413/400 upload rates, not isolated user mistakes.
- Monitor upload-volume capacity and keep generated filenames/path containment.

## 3. Slow Endpoint

### Incident name and description

An API endpoint exceeds the operational target of 500 ms (and therefore remains
well under the stated 500500 ms ceiling). Request completion events expose
`Elapsed`; EF Core command events provide correlated query evidence without
sensitive parameter values. Common causes include N+1 queries, missing eager
loading/projection, absent indexes, blocking external calls, or resource pressure.

### User-visible impact

- Event pages, dashboard, RSVP, or administration screens load slowly or time out.
- Retries can amplify database and API load.
- The frontend may show delayed spinners or generic failure messages.

### Symptoms

- Seq request events show `Elapsed > 500`.
- Multiple EF Core command events share one `RequestId`, suggesting N+1 access.
- A single correlated SQL command is slow, suggesting query shape/indexing.
- API CPU/memory or SQL Server resource use rises; weather calls may hit retry
  or timeout policies.

### Relevant Seq log properties

`Application`, `Environment`, `RequestMethod`, `RequestPath`, `StatusCode`,
`Elapsed`, `RequestId`, `SourceContext`, and EF Core command property `elapsed`.
EF Core sensitive-data logging is not enabled, so parameter values remain
redacted.

### Valid example Seq queries

```text
Application = 'EventBoard.Api' and Elapsed > 500
```

```text
Application = 'EventBoard.Api' and RequestPath = '/api/Events' and Elapsed > 500
```

```text
Application = 'EventBoard.Api' and RequestId = 'REQUEST-ID-FROM-SLOW-RESPONSE'
```

```text
Application = 'EventBoard.Api' and RequestId = 'REQUEST-ID-FROM-SLOW-RESPONSE' and SourceContext = 'Microsoft.EntityFrameworkCore.Database.Command'
```

```text
Application = 'EventBoard.Api' and SourceContext = 'Microsoft.EntityFrameworkCore.Database.Command' and elapsed > 100
```

### Likely root causes

- N+1 database access caused by querying related entities inside a loop.
- Missing `Include`, projection, or `AsNoTracking` on read paths.
- Missing index on a filter/join/order column, stale statistics, or poor plan.
- Returning too many rows or large payloads without paging.
- Slow weather-provider call, retry/circuit-breaker activity, CPU pressure,
  constrained SQL memory, disk contention, or container throttling.

### Step-by-step investigation

1. Reproduce and capture timing plus `X-Request-ID`:

   ```powershell
   1..10 | ForEach-Object {
       $measurement = Measure-Command {
           $response = Invoke-WebRequest -UseBasicParsing http://localhost:8080/api/Events
       }
       [pscustomobject]@{
           StatusCode = $response.StatusCode
           RequestId = $response.Headers["X-Request-ID"]
           ElapsedMs = [math]::Round($measurement.TotalMilliseconds, 2)
       }
   }
   ```

2. Query Seq for `Elapsed > 500`, then pivot on one `RequestId`.
3. Count correlated EF command events. Many similar commands indicate N+1;
   one slow command points toward indexing/query-plan work.
4. Inspect API and SQL resource state:

   ```powershell
   docker stats --no-stream
   docker compose ps
   docker compose logs --no-color --since 15m api
   docker compose logs --no-color --since 15m sqlserver
   ```

5. Inspect the endpoint query and model indexes:

   ```powershell
   Select-String -Path backend/Controllers/*.cs,backend/Services/*.cs -Pattern "Include|Select|AsNoTracking|ToListAsync"
   Select-String -Path backend/Data/AppDbContext.cs -Pattern "HasIndex"
   ```

6. For an approved SQL investigation, connect interactively without putting a
   password in history:

   ```powershell
   docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -d EventBoardDb
   ```

   Use the query text shown by EF logs with representative redacted parameters;
   inspect the actual execution plan and index usage. Do not enable EF sensitive
   data logging in production.

### Configuration/code resolution

- Replace loop-driven relationship access with one projection or appropriate
  `Include`; use `AsNoTracking` for read-only queries.
- Add paging/limits for unbounded collections.
- Add a targeted EF Core index and migration when plan evidence shows a missing
  index; do not add speculative indexes.
- Keep async EF methods and cancellation tokens.
- Tune external-call timeout/retry only from measured evidence; do not hide a
  slow database query by increasing HTTP timeouts.

After code or migration changes:

```powershell
dotnet test EventBoard.Tests/EventBoard.Tests.csproj
docker compose build api
docker compose up -d --no-deps --force-recreate api
```

### Recovery and verification steps

```powershell
1..20 | ForEach-Object {
    (Measure-Command {
        Invoke-WebRequest -UseBasicParsing http://localhost:8080/api/Events | Out-Null
    }).TotalMilliseconds
} | Measure-Object -Average -Minimum -Maximum
```

Verify successful responses, an average/representative response below 500 ms,
no regression in 95th-percentile behavior under the expected load, fewer or
faster correlated EF commands, and no increase in 5xx responses. Confirm the
result in Seq with:

```text
Application = 'EventBoard.Api' and RequestPath = '/api/Events'
```

### Escalation or rollback guidance

- Escalate to the database owner for blocking, plan regressions, storage
  latency, or index changes with material write/storage impact.
- Escalate to the platform owner for sustained CPU, memory, or disk pressure.
- Roll back a query/index change if latency, correctness, write performance, or
  lock contention worsens. Keep the prior image available until verification
  completes.

### Preventive measures

- Track p50/p95/p99 `Elapsed` by endpoint and alert when p95 exceeds 500 ms.
- Add representative query-count/performance tests for high-value endpoints.
- Review EF command counts during code review to catch N+1 patterns.
- Keep indexes represented in EF migrations and validate plans with
  production-like data volumes.
