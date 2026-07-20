# Prompt Provenance

This file inventories prompt material retained in the repository. It does not reconstruct conversational prompts that were not saved, and it does not claim that generated output was accepted without review, testing, or modification.

## Gated implementation briefs

The following repository task files are the authoritative retained prompts for the later implementation phases:

| Prompt source | Requested outcome | Resulting implementation commit |
|---|---|---|
| `tasks/phase-4-admin-user-management.md` | Safe admin user listing, roles, enable/disable behavior, token invalidation | `113b4e4` |
| `tasks/phase-5-admin-statistics.md` | Admin dashboard counts and recent activity | `54db8d3` |
| `tasks/phase-6-user-event-creation.md` | Authenticated event creation and secure image upload | `e23409c` |
| `tasks/phase-7-docker-deployment.md` | Dockerfiles, Compose, Nginx proxying, health and persistence | `b5084a9` |
| `tasks/phase-8documentation-evidence.md` | Final documentation, ADRs, UAT, evidence, acceptance mapping | This documentation phase |

Earlier gated outcomes are traceable through Git history:

| Commit | Outcome |
|---|---|
| `6040048` | Security and startup improvements |
| `40e3523` | RSVP behavior and migration from bookings |
| `7cd7028` | User events and RSVP dashboard |

## Foundational authentication prompts

`backend/docs/AI_PROMPTS_USED.md` records four early prompt themes:

1. JWT token generation and service-layer design.
2. BCrypt password hashing and verification.
3. JWT middleware and request-pipeline configuration.
4. Role-based authorization and protected endpoints.

That file is historical. Some surrounding backend documents contain stale ports, endpoint descriptions, or production-readiness language and must not be used as current acceptance evidence.

## Review and verification policy

For each gated phase, the repository workflow required inspection of current code, implementation limited to the phase scope, execution of relevant builds/tests, review of the Git diff, and a focused commit only after gates passed. Current claims are mapped in `ACCEPTANCE-MATRIX.md` and timestamped in `EVIDENCE.md`.

## What is intentionally omitted

- Secrets, tokens, `.env` values, or production credentials.
- Unavailable verbatim chat history.
- Fabricated screenshots, recordings, command output, or pass results.
- Claims that legacy documentation is current when source inspection shows otherwise.
