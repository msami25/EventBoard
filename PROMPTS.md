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

## AI-assisted FileStorageService clean-code refactoring — 2026-07-21

AI tool: OpenAI Codex. Each suggestion was checked against the real repository,
compiled code, focused characterization tests, the complete test suite, and the
Git diff. AI output was not accepted as evidence by itself.

### 1. Initial senior .NET code-review prompt

> Inspect the complete .NET 8 `FileStorageService`, its interface, static
> validator, result DTO, tests, DI registration, direct callers, and test doubles.
> Identify only quality issues evidenced by the code, covering correctness,
> cancellation, clean code, SOLID, DRY, readability, filesystem security,
> logging, and missing tests. Keep the scope limited to file storage and rank
> fixes suitable for a focused three-hour refactor.

Result: confirmed missing dependency guards, mixed upload responsibilities,
duplicated path resolution, absent cancellation, overwrite-capable file mode,
platform-insensitive containment comparison, and insufficiently focused tests.

### 2. Characterization-test generation prompt

> Before production changes, replace the combined file-storage test with focused
> xUnit characterization tests using a unique disposable temporary directory per
> test. Preserve real `FileValidator` behavior and cover valid PNG storage,
> `/uploads/` path format, GUID names, unsafe client names, physical bytes, empty
> and unsupported files, invalid magic bytes, fallback web root, safe deletion,
> traversal rejection, blank deletion, and cleanup. Ensure every test passes
> against the original implementation.

Result: 14 focused cases passed against the original service; the complete suite
increased from 88 to 101 passing tests.

### 3. Incremental clean-code refactoring prompt

> Refactor `FileStorageService` in small steps without changing normal API
> behavior. Add constructor guards; centralize uploads-directory resolution;
> extract named helpers; introduce clear constants; pass optional cancellation
> through the interface, validator, callers, and file copy; rethrow canceled
> operations; use `FileMode.CreateNew`; retain GUID lowercase filenames and
> `/uploads/{filename}`; and use platform-correct containment comparison. Avoid
> unrelated architecture and fake asynchronous deletion.

Result: implemented in `backend/Services/FileStorageService.cs` and the minimum
set of directly affected interface, validator, caller, and test-double files.

### 4. Test-failure diagnosis prompt

> Diagnose failures without weakening assertions or changing unrelated
> production code. Distinguish application failures from test-fixture and host
> permission failures, then apply the smallest correction.

Result: one traversal test needed its unique content root created before writing
the sentinel. A separate full-suite failure came from the sandbox denying the
Windows EventLog provider. The fixture was corrected, and the unchanged suite
passed with host permission; no unrelated logging code was modified.

### 5. Final self-review and behavior-preservation prompt

> Compare the refactor with baseline SHA
> `769eb9b0b984042ae49eb22d523342503de66301`. Verify unchanged validation,
> magic-byte checks, GUID lowercase names, `/uploads/` result, DTO and controller
> behavior, fallback web root, physical storage, deletion, and traversal defense.
> Verify cancellation is not swallowed, inspect the diff for unrelated files,
> build, run focused tests, run the full suite, scan for secrets and generated
> artifacts, and do not push.

Result: final verification is recorded in
`docs/refactoring/file-storage/REFACTORING_REVIEW.md`.

### 6. Master automation requirements

The master prompt required repository preflight and a clean working tree; a new
`feature/clean-code-refactor-file-storage` branch; baseline build/test evidence;
inspection of real storage code, contracts, DI, callers, tests, and helpers; at
least five evidenced issues; preservation of the full original source in a
non-compiled Markdown file; characterization tests committed before production
changes; small behavior-preserving clean-code, cancellation, overwrite, and path
security improvements; build plus focused/full tests after meaningful changes;
focused commits with specified messages; complete issue/test/AI documentation;
final Git and artifact review; and no push, PR, merge, branch deletion, secret,
or unrelated feature modification.

### 7. Suggestion disposition

| Suggestion | Decision | Reason |
|---|---|---|
| Constructor guards, named helpers, shared path resolution, constants, cancellation, explicit cancellation rethrow, `CreateNew`, and OS-correct containment | Accepted | High-value, small changes supported by the inspected code and tests. |
| Pass cancellation through direct production callers and existing test doubles | Accepted with minimal edits | Required end-to-end cancellation without changing HTTP routes or response contracts. |
| Introduce `IFileValidator` and DI registration | Deferred | Real validator characterization provides stronger behavior evidence here; the abstraction would widen the change set. |
| Introduce a third-party or custom filesystem abstraction | Rejected for this assignment | Too much architecture for the demonstrated risks and three-hour scope. |
| Make deletion asynchronous with `Task.Run` | Rejected | `File.Delete` has no useful async equivalent; `Task.Run` would only move blocking work. |
| Refactor unrelated controllers, logging providers, authentication, frontend, Docker, or schema | Rejected | Explicitly outside scope and unnecessary for behavior preservation. |
