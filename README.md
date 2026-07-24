# EventBoard

EventBoard is a full-stack event discovery and management application. Anonymous visitors can browse events; authenticated users can create events, upload images, manage RSVPs, and view a personal dashboard; administrators can manage users, events, categories, RSVPs, and system statistics.

The application consists of a React/Vite single-page application, an ASP.NET Core 8 API, SQL Server, and an Nginx reverse proxy for the container deployment.

## Documentation

- [Acceptance matrix](ACCEPTANCE-MATRIX.md)
- [User acceptance test plan](UAT-PLAN.md)
- [Validation and evidence record](EVIDENCE.md)
- [Prompt provenance](PROMPTS.md)
- [Architecture decisions](docs/adr/README.md)
- [API controller source](backend/Controllers)

Files under `backend/docs/` predate the gated implementation phases and are retained as historical reference. Where they disagree with this README or the current source, the current source and root documentation are authoritative.

## Architecture

```text
Browser
  |
  | http://localhost:8080
  v
Nginx / React SPA
  |-- /api/* ----> ASP.NET Core API :8080
  |-- /uploads/* -> ASP.NET Core static files
                       |
                       v
                  SQL Server :1433
```

The API uses controllers, application services, repositories, Entity Framework Core, DTO response contracts, JWT bearer authentication, and role-based authorization. Database migrations and idempotent seed logic run during non-test application startup.

See the [architecture decision records](docs/adr/README.md) for the reasons and trade-offs.

## Prerequisites

For the recommended Docker workflow:

- Docker Desktop with the Linux container engine running
- Docker Compose v2 or later

For host development:

- .NET SDK capable of targeting .NET 8
- Node.js and npm
- SQL Server LocalDB or another SQL Server instance

Validated tool versions are recorded in [EVIDENCE.md](EVIDENCE.md).

## Run with Docker

1. Create a local environment file:

   ```powershell
   Copy-Item .env.example .env
   ```

2. Set unique local values for `MSSQL_SA_PASSWORD`, `JWT_SECRET_KEY`, and
   `SEED_ADMIN_PASSWORD` in `.env`. Do not commit this file.

3. Validate and start the stack:

   ```powershell
   docker compose config
   docker compose up --build -d
   docker compose ps
   ```

4. Open the application at `http://localhost:8080` and the local Seq dashboard
   at `http://localhost:5341`.

5. Inspect logs when needed:

   ```powershell
   docker compose logs --no-color
   ```

6. Stop the stack without deleting data:

   ```powershell
   docker compose down
   ```

The `sqlserver-data`, `event-uploads`, and `seq-data` named volumes preserve
database, upload, and log data across ordinary `down`/`up` cycles.
`docker compose down -v` permanently removes that local data.

### Docker services

| Service | Container port | Host exposure | Purpose |
|---|---:|---:|---|
| `frontend` | 80 | `${EVENTBOARD_HTTP_PORT:-8080}` | Nginx, SPA assets, API/upload proxy |
| `api` | 8080 | Internal only | ASP.NET Core API and static uploads |
| `sqlserver` | 1433 | Internal only | SQL Server Express database |
| `seq` | 80 UI/API; 5341 ingestion | `5341` maps to UI/API port 80 | Local structured-log dashboard and ingestion |

Compose waits for SQL Server health before starting the API and for API health
before starting the frontend. The API `/health` probe includes an EF Core
database check. Successful health noise is excluded from normal sinks, while
warnings and failures remain visible. The
API sends structured events to `http://seq:5341` over the Compose network and
does not depend on Seq startup, so a monitoring outage cannot block the API or
its Console sink.

The Compose Seq instance explicitly opts out of authentication for local
development. Never expose this profile publicly. Production deployments must
enable Seq authentication, restrict dashboard access, require an ingestion API
key, use TLS, and supply credentials through a secret store rather than tracked
configuration.

## Run on the host

Install frontend dependencies once:

```powershell
npm install --prefix event-board-frontend
```

Start the API and frontend in separate terminals:

```powershell
dotnet run --project backend/EventBoard.Api.csproj
npm run dev --prefix event-board-frontend
```

The checked-in development profile serves the API at `http://localhost:5100`; Vite normally serves the frontend at `http://localhost:5173`. The frontend fallback API URL is `http://localhost:5100/api`, and the API CORS policy permits `http://localhost:5173`.

No signing key or seed password is checked in. Supply them through environment
variables, .NET user secrets, or an appropriate deployment secret store.

## Configuration

| Setting | Required for Docker | Description |
|---|---|---|
| `MSSQL_SA_PASSWORD` | Yes | Local SQL Server `sa` password |
| `JWT_SECRET_KEY` | Yes | Symmetric JWT signing key |
| `SEED_ADMIN_PASSWORD` | On a fresh database | Initial administrator password; startup fails closed when the administrator must be created and this is absent |
| `SEED_SAMPLE_USER_PASSWORD` | No | Optional shared password for local sample users; when absent, sample accounts receive random unknown passwords |
| `EVENTBOARD_HTTP_PORT` | No | Frontend host port; defaults to `8080` |
| `JWT_ISSUER` | No | JWT issuer; defaults to `EventBoardApi` |
| `JWT_AUDIENCE` | No | JWT audience; defaults to `EventBoardClient` |
| `WEATHER_API_KEY` | No | OpenWeather key; weather degrades gracefully when absent |
| `Seq__ServerUrl` | No on host; set by Compose | Seq ingestion URL; defaults to `http://localhost:5341`, while Compose uses `http://seq:5341` |

The API connection string is assembled inside Compose and uses the internal `sqlserver` service name. Browser-facing code uses the relative `/api` base path and never exposes Docker service names.

## Main UI routes

| Route | Access | Purpose |
|---|---|---|
| `/` | Public | Search and browse events |
| `/event/:id` | Public; RSVP controls require login | Event details, weather, RSVP |
| `/login`, `/register` | Public | Authentication |
| `/dashboard` | Authenticated | Current user's events and RSVPs |
| `/events/create` | Authenticated | Create an event with an image |
| `/admin` | Admin | Statistics dashboard |
| `/admin/events` | Admin | Event and image management |
| `/admin/categories` | Admin | Category management |
| `/admin/rsvps` | Admin | RSVP administration |
| `/admin/users` | Admin | Role and account-status management |

## API summary

| Area | Routes | Access |
|---|---|---|
| Authentication | `POST /api/Auth/register`, `login`, `refresh`, `logout` | Public except logout |
| Events | `GET /api/Events`, `GET /api/Events/{id}`, weather | Public |
| Event creation | `POST /api/Events` using multipart form data | Authenticated |
| Event management | `PUT`, `DELETE`, image upload under `/api/Events/{id}` | Admin |
| Categories | `GET /api/Categories` | Public |
| Category management | `POST`, `DELETE /api/Categories` | Admin |
| RSVP | `/api/events/{eventId}/rsvp` and `/counts` | Authenticated |
| Personal dashboard | `/api/users/me/events`, `/api/users/me/rsvps` | Authenticated |
| Admin users | `/api/admin/users` and role/status patches | Admin |
| Admin statistics | `/api/admin/statistics` | Admin |
| Admin RSVP list | `/api/rsvps` | Admin |
| Reports | `/api/Reports/rsvp-tallies` and compatibility alias | Admin |

Response DTOs exclude password hashes, refresh tokens, and navigation graphs. Ownership-sensitive operations derive identity from validated JWT claims rather than client-supplied user IDs.

## Development seed data

Startup seeds an administrator and sample accounts/events only when missing. No
seed password is stored in source. A fresh database requires
`SeedData__AdminPassword` (mapped from `SEED_ADMIN_PASSWORD` by Compose);
sample accounts receive random unknown passwords unless
`SeedData__SampleUserPassword` is explicitly supplied for local evaluation.

## Validation

Run from the repository root:

```powershell
dotnet build backend/EventBoard.Api.csproj
dotnet test EventBoard.Tests/EventBoard.Tests.csproj
npm run build --prefix event-board-frontend
docker compose config
docker compose build
```

Request completion events include `RequestMethod`, `RequestPath`, `StatusCode`,
`Elapsed`, `RequestId`, `Application`, and `Environment`. Responses also return
the identifier in `X-Request-ID`. Successful health-check noise is suppressed.
Operational incident procedures and tested Seq
queries are in [runbook.md](runbook.md).

On Windows systems that block `npm.ps1`, use `npm.cmd` with the same arguments. The most recent exact results and warnings are in [EVIDENCE.md](EVIDENCE.md).

## Security and operational notes

- Access tokens are short-lived JWTs; refresh tokens are persisted, rotated, and sent as HttpOnly cookies.
- Disabled users and stale authentication versions are rejected during token validation.
- Role/status changes revoke refresh tokens and invalidate stale access tokens.
- The access-token blacklist is in memory and therefore resets when the API process restarts.
- Uploaded files are type, size, signature, and path validated before storage.
- Docker uses HTTP on localhost. TLS termination and persistent Data Protection keys are deployment responsibilities.
- Do not commit `.env`, signing secrets, production connection strings, tokens, uploads, logs, or database files.

## Evaluation

Use [UAT-PLAN.md](UAT-PLAN.md) for a repeatable role-based walkthrough and Loom recording order. Use [ACCEPTANCE-MATRIX.md](ACCEPTANCE-MATRIX.md) to trace each capability to automated and manual evidence. The evidence record distinguishes completed machine verification from screenshots and recording steps that still require a human.
