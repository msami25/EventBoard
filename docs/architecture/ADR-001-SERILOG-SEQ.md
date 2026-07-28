# ADR-001: Serilog with Seq for Centralized Structured Logging

- **Status:** Accepted
- **Date:** 2026-07-28

## Context and decision drivers

EventBoard is a containerized ASP.NET Core 8 API with SQL Server and a React
frontend. Operators need searchable request and application events, correlation
by request identifier, useful latency/error fields, and logs that survive API
container replacement. Monitoring must not become an API startup dependency,
and local console output must remain available during a Seq outage.

This decision records the implementation already present in the repository:

- `backend/Program.cs` makes Serilog the ASP.NET Core logging provider, enriches
  events with application, environment, and request identifiers, writes to the
  Console and Seq sinks, and emits structured request-completion events.
- `backend/appsettings.json` defines Serilog minimum-level overrides and the
  default Seq ingestion URL.
- `backend/EventBoard.Api.csproj` references `Serilog.AspNetCore` and
  `Serilog.Sinks.Seq`.
- `docker-compose.yml` runs Seq with a persistent `seq-data` volume and gives the
  API the internal ingestion URL. The API does not depend on Seq startup.
- `runbook.md` uses Seq properties and queries in incident procedures.

Serilog and Seq have separate roles. **Serilog** creates, enriches, filters, and
routes structured log events from the application. **Seq** receives those
events and provides durable storage, indexing, query, dashboards, and alerting.

## Options considered

### Serilog and Seq

Provides structured events through the existing `ILogger<T>` calls, dual
Console/Seq delivery, request timing and correlation, persistent centralized
query, and a locally reproducible operational dashboard. It adds another
service to operate and secure.

### Console/file logging only

Has fewer components and works well for immediate container diagnostics.
However, container-local files require separate collection and rotation, while
raw console streams alone provide weaker retention, cross-request querying,
dashboards, and incident analysis.

### Application Insights or another managed platform

Offers managed ingestion, retention, dashboards, alerting, and broader tracing
integration. It introduces vendor and network dependency, recurring cost, data
residency considerations, and environment-specific configuration not currently
present in this repository.

## Decision

Use Serilog as the API's structured logging pipeline, with independent Console
and Seq sinks. Use Seq as the centralized store and operational query/dashboard
service. Keep Seq outside the API's startup dependency chain so loss of the
monitoring service does not make EventBoard unavailable.

The Compose Seq profile is suitable only for local, non-public development.
Production adoption requires authenticated and encrypted ingestion and
dashboard access, explicit retention/backup policies, alert ownership, and
capacity planning.

## Consequences

### Positive

- Existing `ILogger<T>` events and request completions share structured fields.
- `RequestId`, route, status, elapsed time, application, and environment support
  incident correlation and performance investigation.
- Console output remains available when Seq is unreachable.
- The named Seq volume preserves local history across ordinary Compose
  recreation, and the runbook contains repository-specific queries.

### Negative

- Seq consumes storage and compute and requires upgrades, retention, backup,
  health monitoring, and access administration.
- Two sinks can duplicate storage and require consistent level/filter policy.
- Network ingestion may buffer or lose events during extended outages; logging
  is operational evidence, not a guaranteed audit ledger.
- High-cardinality properties or excessive event volume can raise query and
  storage costs.

## Security and privacy

Logs must not contain passwords, JWTs, refresh tokens, cookies, authorization
headers, API keys, full connection strings, request bodies, or sensitive
uploads. User identifiers and email addresses are personal data and should be
logged only when justified, minimized, access-controlled, and retained under an
approved policy. Production Seq must use authentication, least-privilege
dashboard and ingestion credentials, TLS, network restrictions, secret-store
configuration, and auditable access. The checked-in Compose setting that
disables Seq authentication must never be exposed publicly.

## Operational implications

- Monitor Seq ingestion, disk usage, retention, backups, and query performance.
- Keep alerts focused on actionable signals such as repeated startup failures,
  elevated `StatusCode`, and latency; suppress healthy probe noise.
- Preserve request identifiers across proxies and return `X-Request-ID` to aid
  support correlation.
- Test API behavior during Seq unavailability and document restore/retention
  procedures. Do not delete `seq-data` during routine incident response.

## Superseding conditions

Revisit this ADR if EventBoard moves to a managed observability platform,
requires vendor-neutral OpenTelemetry traces/metrics/logs, faces regulatory data
residency or audit-ledger requirements Seq cannot meet, cannot satisfy scale or
availability targets economically, or adopts an organization-wide monitoring
standard. A replacement ADR must define migration, retention, access control,
and continuity for existing operational history.
