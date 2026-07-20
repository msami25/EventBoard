# Gate Phase 6: Docker Deployment

## Goal

Provide a reproducible, production-oriented local deployment for the API, React client, and SQL Server.

## Previous Phases

Assume Gate Phases 1-5 are committed and passing. Containerize the existing behavior without adding application features.

## Scope

- Backend and frontend Dockerfiles.
- Docker Compose orchestration with SQL Server.
- Persistent upload and database storage.
- Environment-driven configuration and startup migration behavior.

## Out of Scope

Feature work, user management changes, statistics changes, cloud infrastructure, CI/CD, and final evidence documentation.

## Git Workflow

Verify a clean Phase 5 branch, then create `feature/gate-phase-6-docker-deployment`. Do not modify earlier phase branches.

## Repository Inspection

Inspect ports, connection strings, Vite API configuration, static uploads, migrations/startup seeding, health behavior, `.gitignore`, and existing deployment files before creating duplicates.

## Implementation Requirements

Use multi-stage builds, non-development runtime settings, service health/dependency controls, named volumes, and environment variables. Do not bake secrets into images. Ensure browser-to-API URLs work from the host.

## Backend Tasks

Create the API image and container configuration. Preserve startup migrations/seeding, uploads, HTTPS assumptions, and graceful startup against a not-yet-ready database.

## Frontend Tasks

Create the production frontend image and server configuration, including SPA fallback and correct API routing/configuration.

## Database Tasks (only if required)

Configure SQL Server container credentials, health checks, and persistent storage. Do not alter application schema except through existing migrations.

## Tests Required

Validate image builds, Compose configuration, service startup, migration on a fresh volume, persistence after restart, upload persistence, frontend/API connectivity, and existing automated tests.

## Validation Commands

```text
git status
git branch --show-current
dotnet build backend/EventBoard.Api.csproj
dotnet test EventBoard.Tests/EventBoard.Tests.csproj
npm run build --prefix event-board-frontend
docker compose config
docker compose build
docker compose up -d
docker compose ps
```

## Manual Verification

Open the deployed UI, authenticate, exercise an API-backed page, upload an image, restart services, verify persistence, and inspect service health/logs.

## Expected Deliverables

Dockerfiles, ignore files, Compose configuration, environment example, startup verification results, volume/port summary, and operational commands.

## Commit Rules

Stage only Phase 6 deployment files after validation passes. Commit as `chore: add Docker deployment`. Do not push. Do not commit secrets or local volumes.

## Success Criteria

One documented Compose workflow starts all services from a clean environment, applies migrations, and preserves database/uploads across restarts.

