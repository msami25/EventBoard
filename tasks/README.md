# Gate Phase Task Workflow

## Purpose

This folder defines reusable, phase-scoped instructions for Codex CLI. Each file is the source of truth for one remaining Gate phase and should be referenced directly in the phase prompt.

## Phase Isolation

Execute one phase at a time. Start only after the previous phase is committed and its working tree is clean. A phase may reuse completed behavior but must not redesign it or implement requirements assigned to later files.

Branch names follow `feature/gate-phase-<number>-<topic>`, for example `feature/gate-phase-4-admin-user-management`. Create the branch from the committed previous-phase branch; never work directly on `main` or an earlier phase branch.

## Implementation Workflow

1. Read `AGENTS.md` and the selected phase file.
2. Confirm the current branch, clean status, and previous-phase commit.
3. Inspect relevant code, migrations, tests, and configuration before editing.
4. Present a concise plan. Continue unless a major architectural conflict requires approval.
5. Implement only the selected phase, preserving established DTO, service, authorization, UI, and test patterns.

## Review and Testing Workflow

Review the complete diff for scope, security, generated artifacts, and accidental changes. Run every validation command listed in the phase file. Add focused automated tests and perform the documented manual checks. Never claim a command passed unless it ran successfully.

## Commit Workflow

Commit only when required validation passes. Stage only phase files, use the exact commit message specified by the task, and do not push unless explicitly requested. If validation fails, do not commit; report and fix only phase-caused failures.

## Preservation Rules

- Never discard or overwrite uncommitted work.
- Do not rewrite previous migrations or weaken existing acceptance criteria.
- Avoid unrelated refactoring, formatting, dependency upgrades, or documentation.
- Keep compatibility with completed security, RSVP, and dashboard phases.
- One phase must never implement another because mixed scope obscures review, complicates rollback, invalidates acceptance evidence, and creates branch dependencies that Codex cannot verify independently.

