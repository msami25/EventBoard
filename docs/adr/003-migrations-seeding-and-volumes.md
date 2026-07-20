# ADR-003: Startup migrations, idempotent seed data, and named volumes

- Status: Accepted
- Date: 2026-07-20

## Context

A fresh environment must become usable without a separate manual migration step, while container restarts must preserve the database and uploaded images. SQL Server can be reachable before it is ready for migrations.

## Decision

Outside the `Testing` environment, apply pending EF Core migrations and run idempotent seed logic during API startup. Retry initialization up to six times with bounded exponential delays and a fresh dependency-injection scope per attempt.

In Compose, gate API startup on SQL Server health and frontend startup on API health. Persist `/var/opt/mssql` and `/app/wwwroot/uploads` in separate named volumes.

## Consequences

- A clean Compose project applies all migrations and seeds required evaluation data automatically.
- Normal `docker compose down` and `up -d` cycles retain database and upload state.
- `docker compose down -v` intentionally destroys local application data.
- Multiple API replicas would need deployment-level migration coordination; the current Compose design runs one API instance.
- Seed credentials are suitable only for local evaluation and must be replaced or disabled in shared environments.
