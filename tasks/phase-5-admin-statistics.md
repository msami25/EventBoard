# Gate Phase 5: Admin Statistics

## Goal

Deliver an accurate, admin-only statistics dashboard covering events, users, and RSVP responses.

## Previous Phases

Assume Gate Phases 1-4 are committed and passing. Reuse established authorization, DTO, admin layout, RSVP status, and testing conventions.

## Scope

- Admin dashboard counts and RSVP statistics.
- Reporting endpoints with efficient aggregate queries.
- Clear cards and charts when they materially improve interpretation.

## Out of Scope

User management changes, Docker, deployment, final documentation, and unrelated event/RSVP features.

## Git Workflow

Verify a clean Phase 4 branch, then create `feature/gate-phase-5-admin-statistics`. Do not modify earlier phase branches.

## Repository Inspection

Inspect report models/controllers, RSVP tallies, admin dashboard components, chart dependencies, EF indexes, response DTOs, and test data. Avoid duplicate endpoints or libraries.

## Implementation Requirements

Require Admin authorization. Define calculation semantics explicitly, return DTOs, use async no-tracking aggregate queries, avoid N+1 access, and handle empty datasets and null categories safely.

## Backend Tasks

Add or consolidate reporting endpoints for required totals and RSVP breakdowns. Keep payloads minimal and calculations consistent with Yes/Maybe/No values.

## Frontend Tasks

Render loading, empty, error, and retry states. Present accessible count cards and use charts only if existing dependencies or a lightweight implementation suffice.

## Database Tasks (only if required)

No schema change is expected. Add an index migration only when query evidence demonstrates a Phase 5 need; document the reason.

## Tests Required

Cover aggregate accuracy, all RSVP statuses, empty data, category/event grouping where required, Admin access, `401`/`403`, response safety, and frontend compilation.

## Validation Commands

```text
git status
git branch --show-current
dotnet build backend/EventBoard.Api.csproj
dotnet test EventBoard.Tests/EventBoard.Tests.csproj
npm run build --prefix event-board-frontend
```

## Manual Verification

Compare dashboard values with seeded records, verify empty/error states, test Admin access, and confirm non-Admins cannot load reports.

## Expected Deliverables

Reporting DTOs/endpoints, admin statistics UI, focused tests, optional justified migration, validation results, and calculation notes.

## Commit Rules

Stage only Phase 5 files after validation passes. Commit as `feat: add admin statistics dashboard`. Do not push.

## Success Criteria

Statistics are accurate, authorized, efficient, understandable, safe on empty data, and compatible with previous phases.

