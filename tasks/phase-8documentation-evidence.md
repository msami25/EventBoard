# Gate Phase 7: Documentation and Evidence

## Goal

Produce concise project documentation, architectural records, acceptance evidence, and a repeatable final demonstration plan.

## Previous Phases

Assume Gate Phases 1-6 are committed and passing. Document only verified behavior and commands; do not change implementation to match documentation.

## Scope

- Root README and relevant setup/use guidance.
- ADRs, `PROMPTS.md`, `UAT-PLAN.md`, and `EVIDENCE.md`.
- Final acceptance verification and Loom preparation.

## Out of Scope

Application features, bug fixes, refactoring, migrations, dependency changes, Docker redesign, and fabricated evidence.

## Git Workflow

Verify a clean Phase 6 branch, then create `feature/gate-phase-7-documentation-evidence`. Do not modify earlier phase branches.

## Repository Inspection

Inventory existing documentation before writing. Inspect actual routes, configuration, scripts, migrations, test results, UI flows, and Git history. Consolidate or link existing material rather than duplicating it.

## Implementation Requirements

Use accurate commands, paths, prerequisites, configuration examples, and acceptance mappings. Clearly distinguish automated results, manual evidence, limitations, and steps still requiring a human recording.

## Backend Tasks

None. Document verified API architecture, security, migrations, and operational behavior only.

## Frontend Tasks

None. Document verified routes and user/admin workflows only.

## Database Tasks (only if required)

None. Describe migration and persistence behavior established by previous phases.

## Tests Required

Do not add tests. Execute the complete existing validation suite and record exact results, dates, environment, warnings, and failures without suppression.

## Validation Commands

```text
git status
git branch --show-current
dotnet build backend/EventBoard.Api.csproj
dotnet test EventBoard.Tests/EventBoard.Tests.csproj
npm run build --prefix event-board-frontend
docker compose config
docker compose build
```

## Manual Verification

Execute the UAT plan across anonymous, user, and Admin roles. Capture evidence for security, RSVP, dashboards, management, statistics, deployment, persistence, and error states. Prepare a short Loom sequence with prerequisites, test accounts, narration order, and evidence checklist.

## Expected Deliverables

Updated README, focused ADRs, `PROMPTS.md`, `UAT-PLAN.md`, `EVIDENCE.md`, acceptance matrix, exact validation results, known limitations, and Loom recording plan.

## Commit Rules

Stage documentation/evidence files only after claims are verified. Commit as `docs: add final project evidence`. Do not push. Never commit credentials or sensitive screenshots.

## Success Criteria

A new contributor can run and evaluate the system, every acceptance criterion maps to truthful evidence, architectural decisions are traceable, and the Loom recording can be completed without improvisation.
