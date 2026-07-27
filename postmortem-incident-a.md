# Incident A Postmortem: Misconfigured Database Environment Variable

**Assessment date:** 2026-07-24  
**Simulation execution:** 2026-07-27, Asia/Karachi (UTC+05:00)  
**Incident Commander:** Muhammad Samiullah  
**Severity:** SEV-2 simulation. Database-backed API requests returned HTTP 500 while
the API process remained available. This was a controlled local exercise; no real
users or production data were affected.

## Summary

`ConnectionStrings__DefaultConnection`, the Compose environment key consumed as
`ConnectionStrings:DefaultConnection`, was temporarily directed to a nonexistent
SQL host. EventBoard normally migrates and seeds before `app.Run()`, retrying six
times and then terminating, so the isolated simulation also set
`DatabaseInitialization__Enabled=false`. This was necessary to test the requested
running-process/request-failure mode without weakening the final startup checks.
The invalid target had no reachable SQL instance, so it could not create a database.

## Timeline

| Time (+05:00) | Event |
|---|---|
| 10:45:44.408 | Incident started; isolated override applied. |
| 10:45:49.731 | Only the API container was recreated and its process started. |
| 10:47:00.164 | Detection request began. |
| 10:47:03.613 | Seq recorded `GET /api/Events`, HTTP 500, 1908.168 ms. |
| 10:48:45.280 | Correlated Seq exceptions confirmed invalid SQL connectivity. |
| 10:49:05.555 | Mitigation began: override removed and normal API recreated. |
| 10:49:37.264 | API healthy; event-list, frontend, and health smoke tests passed. |
| 10:49:37.663 | Seq recorded recovered request, HTTP 200, 4.906 ms. |

## Detection and safe Seq evidence

The client received generic RFC 9110 Problem Details with status 500 and title
`An unexpected error occurred.` It received no stack trace, SQL host detail,
connection string, or credential. The request-completion query was:

```text
Application = 'EventBoard.Api' and RequestPath = '/api/Events' and StatusCode = 500
```

Safe evidence: application `EventBoard.Api`; environment `Production`; method
`GET`; path `/api/Events`; status `500`; elapsed `1908.168426` ms; request ID
`0HNNBK99L4BVL:00000001`. Correlation query:

```text
Application = 'EventBoard.Api' and RequestId = '0HNNBK99L4BVL:00000001'
```

It returned the completion event and two server-side exception events whose
allowlisted exception type was `Microsoft.Data.SqlClient.SqlException`. Exception
messages were deliberately not copied because connection failures can contain
configuration details.

## Root cause and contributing factors

The root cause was an invalid runtime value for the SQL connection environment
variable. A database-dependent controller attempted SQL access and failed.
Contributing factors were EventBoard's dependence on SQL for core reads and the
absence of pre-request runtime configuration validation. The normal fail-fast
migration path is protective, but made the exact simulation behavior impossible
without disabling initialization in the isolated override.

## Resolution, recovery, and verification

Trigger:

```powershell
docker compose -f docker-compose.yml -f docker-compose.incident-a.override.yml up -d --no-deps --force-recreate api
```

Recovery removed the temporary override file and restored normal configuration
without displaying its value:

```powershell
docker compose up -d --no-deps --force-recreate api
```

The recovered API became healthy. Three `/api/Events` checks returned 200 in
116.869, 15.503, and 9.216 ms; `/`, `/health`, and Seq also returned 200. Seq
verification used:

```text
Application = 'EventBoard.Api' and RequestId = '0HNNBKB57B2U8:00000001' and StatusCode = 200
```

The matching request was 4.906443 ms. The invalid override was deleted and the
default startup migration behavior remained enabled.

## Lessons learned and preventive measures

- Preserve fail-fast migration behavior in normal deployments.
- Validate required configuration presence and use secret-store/deployment checks
  before rollout without logging resolved values.
- Alert on 5xx request completions and database health failure, correlated by
  `RequestId`.
- Keep recovery procedures focused on restoring configuration and recreating only
  the affected service.

## AI assistance and human validation

AI assisted with repository inspection, the isolated trigger design, command
execution, safe Seq queries, and draft analysis. Muhammad Samiullah retains
incident-command and human sign-off responsibility. Every HTTP status, elapsed
time, timestamp, container state, Seq event, correlation, and recovery claim was
checked against direct local Docker/Seq output; secret-bearing exception content
was excluded. The Incident Commander should review this safe evidence before
commit.
