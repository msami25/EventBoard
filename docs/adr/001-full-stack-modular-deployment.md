# ADR-001: Full-stack modular deployment

- Status: Accepted
- Date: 2026-07-20

## Context

EventBoard needs a browser application, an HTTP API, relational persistence, and a repeatable local deployment. The frontend must not expose internal container hostnames, and public assets and API requests should share one browser origin in Docker.

## Decision

Use a React/Vite SPA, an ASP.NET Core 8 API, and SQL Server. In Docker, serve compiled frontend assets with Nginx and proxy `/api/` and `/uploads/` to the internal `api:8080` service. Expose only the Nginx service on the host.

Keep backend controllers thin where phase services exist, use EF Core for persistence, and return DTOs instead of entities for public and authenticated read models.

## Consequences

- The browser uses one origin and relative `/api` URLs.
- API and SQL Server ports remain internal to the Compose network.
- Local host development still uses Vite on port 5173 and the API on port 5100.
- Nginx becomes part of upload-size and proxy behavior.
- The system is a modular monolith, not independently deployable domain microservices.
