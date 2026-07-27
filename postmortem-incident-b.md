# Incident B Postmortem: Slow Detailed Events Endpoint

**Assessment date:** 2026-07-24  
**Simulation execution:** 2026-07-27, Asia/Karachi (UTC+05:00)  
**Incident Commander:** Muhammad Samiullah  
**Severity:** SEV-2 simulation. A new detailed listing exceeded three seconds on
a cold request and could cause user timeouts. This was controlled locally; no
production users or personal data were involved.

## Summary

A new `GET /api/Events/detailed` feature was exercised against 400 identifiable
`PHASE3-LOAD-` events in the real SQL Server container. The temporary
implementation filtered and paged on the server, then queried category, organizer,
and RSVP counts separately for every item. A 400-item request executed 1,202 SQL
commands and took 3.138 seconds at the client. The production fix replaced the
loop with a read-only DTO projection, retained server-side filtering, and bounded
page size to 200.

## Timeline

| Time (+05:00) | Event |
|---|---|
| 10:53:13.953 | Temporary N+1 build began after creating 400 controlled rows. |
| 10:56:57.493 | Initial 200-item measurements began; slowest was 1.877 s. |
| 10:58:54.118 | Reasonable load increased to the full 400-row bounded page. |
| 10:58:57.290 | Seq recorded the incident request at 3120.610 ms. |
| 10:59:39.233 | Diagnosis completed: 1,202 correlated EF command events. |
| 11:00:54.529 | Optimized image build and mitigation began. |
| 11:01:54.024 | Warmed verification measurements began. |
| 11:02:46.843 | Load data/diagnostic override removed; normal API recreated. |

## Detection and timing evidence

Client measurements for the 400-item N+1 request were 3138.165, 1353.388, and
1034.592 ms. No artificial database latency was used; the first real Docker/SQL
request crossed the three-second incident threshold. Seq query:

```text
Application = 'EventBoard.Api' and RequestPath = '/api/Events/detailed' and Elapsed > 3000
```

Seq recorded application `EventBoard.Api`, environment `Production`, method `GET`,
path `/api/Events/detailed`, status `200`, elapsed `3120.610347` ms, and request
ID `0HNNBKGC2VBCN:00000001`. Command correlation query:

```text
Application = 'EventBoard.Api' and RequestId = '0HNNBKGC2VBCN:00000001' and SourceContext = 'Microsoft.EntityFrameworkCore.Database.Command'
```

It returned exactly 1,202 command events, from 10:58:54.353 to 10:58:57.247
+05:00. Sensitive EF data logging remained disabled.

## Root cause and contributing factors

The precise bottleneck was three awaited EF Core queries inside the per-event
loop: category name, organizer name, and grouped RSVP counts. Together with count
and page queries, the shape was `2 + (3 × 400) = 1,202` commands. The controlled
dataset size exposed round-trip amplification; a cold container/query path made
the impact cross three seconds. No missing index was asserted: existing keys and
the `(EventId, UserId)` RSVP index supported the optimized query, while command
count—not a proven scan—was the dominant evidence.

## Resolution and before/after measurements

The loop was removed. The final endpoint uses `AsNoTracking`, composes optional
category/date/title filters in SQL, orders and paginates before materialization,
projects only response DTO fields, and calculates RSVP status counts in the same
projected SQL command. Page size is limited to 200.

| Measurement | Before | After |
|---|---:|---:|
| Dataset | 400 controlled events | 400 controlled events |
| Returned items | 400 | 200 (production maximum) |
| EF commands/request | 1,202 | 2 |
| Individual client timings | 3138.165, 1353.388, 1034.592 ms | 23.170, 16.222, 14.454, 13.999, 16.475 ms |
| Median | 1353.388 ms | 16.222 ms |
| Slowest | 3138.165 ms | 23.170 ms |

The optimized Seq request (`0HNNBKHVNO5BE:00000001`) was 16.038789 ms and had
exactly two correlated EF command events. The endpoint returned the expected
400 total matches, a five-item requested page, and only matching titles.

## Verification, lessons, and prevention

Two focused endpoint tests cover filtering/DTO correctness and the page-size
limit. The controlled 400 rows were deleted (verified 400 before, zero after).
Temporary EF command verbosity was removed; the tracked default is `Warning`.

- Treat queries inside result loops as a release blocker.
- Require bounded pagination and DTO projection for list features.
- Use request timing plus correlated command counts; do not infer an index problem
  without query-plan evidence.
- Keep a focused correctness test and alert on detailed-list requests over 500 ms.

## AI assistance and human validation

AI assisted with the controlled N+1 implementation, command execution, evidence
queries, optimization, tests, and draft analysis. Muhammad Samiullah retains
incident-command and human sign-off responsibility. All dataset counts, command
counts, timestamps, timings, HTTP results, and Seq fields were checked against
direct output from the real local Compose stack. The Incident Commander should
review this safe evidence before commit. AI suggestions for caching, compiled
queries, and a new index were rejected as unjustified by the observed bottleneck.
