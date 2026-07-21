# AI Prompts Used

This log records prompts used during EventBoard testing, coverage, and UAT work.
Where the exact earlier wording was unavailable, the entry is explicitly marked
as reconstructed. Reconstructed prompts preserve the request's intent without
claiming to be verbatim transcripts.

## 1. Initial unit-test generation

- Phase/date: Initial testing implementation, before 2026-07-21
- AI tool: AI coding assistant (tool name was not recorded)
- Prompt text: “Analyze the .NET 8 EventBoard application and add xUnit/Moq unit tests for important service success paths, validation failures, exceptions, authorization behavior, and edge cases.”
- Provenance: Reconstructed from development notes
- Purpose: Establish an initial unit-test baseline.
- Resulting files: `EventServiceTests.cs`, `JwtTokenServiceTests.cs`
- Outcome: Accepted with later review and expansion.

## 2. Integration-test generation

- Phase/date: Initial testing implementation, before 2026-07-21
- AI tool: AI coding assistant (tool name was not recorded)
- Prompt text: “Add ASP.NET Core integration tests using `WebApplicationFactory`, EF Core InMemory, and a test authentication handler for public, unauthorized, forbidden, and admin event API behavior.”
- Provenance: Reconstructed from development notes
- Purpose: Verify routing, status codes, authentication, and seeded event data.
- Resulting files: `EventsApiTests.cs`, `CustomWebApplicationFactory.cs`, `TestAuthHandler.cs`
- Outcome: Accepted and retained.

## 3. Direct AuthService test generation

- Phase/date: Mentor-review remediation, 2026-07-21
- AI tool: OpenAI Codex
- Prompt text: “Keep `AuthControllerTests`, classify it correctly as a controller test, and add direct behavior-focused `AuthServiceTests` using the project's real interfaces and models.”
- Provenance: Reconstructed from the mentor-review prompt and implementation notes
- Purpose: Test authentication business logic without going through a controller.
- Resulting files: `EventBoard.Tests/UnitTests/AuthServiceTests.cs`
- Outcome: Edited to match this branch's exact interfaces; accepted after tests passed.

## 4. Duplicate-email registration test

- Phase/date: AuthService registration coverage, 2026-07-21
- AI tool: OpenAI Codex
- Prompt text: “Test duplicate-email registration directly on `AuthService`; assert a safe failure and verify user creation and token persistence are never called.”
- Provenance: Reconstructed from the mentor-review prompt
- Purpose: Prove duplicate registration cannot create a second account or credentials.
- Resulting files: `AuthServiceTests.cs`
- Outcome: Accepted; this branch has no separate repository `SaveChanges` method to verify.

## 5. Wrong-password login test

- Phase/date: AuthService login coverage, 2026-07-21
- AI tool: OpenAI Codex
- Prompt text: “Given a real BCrypt password hash, call `AuthService.LoginAsync` with the wrong password; assert the generic invalid-credentials response and verify no access or refresh tokens are generated.”
- Provenance: Reconstructed from the mentor-review prompt
- Purpose: Verify failed authentication stops before token issuance.
- Resulting files: `AuthServiceTests.cs`
- Outcome: Accepted and passing.

## 6. Revoked refresh-token test

- Phase/date: AuthService refresh coverage, 2026-07-21
- AI tool: OpenAI Codex
- Prompt text: “Call `AuthService.RefreshTokenAsync` with a stored token whose `RevokedAt` is set; assert rejection, no user lookup, no token generation, and no new refresh-token persistence.”
- Provenance: Reconstructed from the mentor-review prompt
- Purpose: Prove revoked refresh tokens cannot become valid again.
- Resulting files: `AuthServiceTests.cs`
- Outcome: Accepted and passing.

## 7. Coverage-gap analysis

- Phase/date: Coverage review, 2026-07-21
- AI tool: OpenAI Codex
- Prompt text: “Generate fresh XPlat coverage, inspect overall and per-service line/branch values, distinguish stale reports, and identify valuable uncovered branches without changing production logic for coverage alone.”
- Provenance: Reconstructed from the executed review workflow
- Purpose: Establish honest coverage targets and select two official services.
- Resulting files: `TESTING.md`; generated `coverage.cobertura.xml`
- Outcome: Accepted; overall and service-level interpretations are reported separately.

## 8. Additional uncovered-branch tests

- Phase/date: Service coverage improvement, 2026-07-21
- AI tool: OpenAI Codex
- Prompt text: “Add meaningful missing-path tests to `AuthService` and `EventService`, including empty inputs, unknown identities, expired tokens, missing users, token rotation, exception handling, logout rejection, and deletion of a nonexistent event.”
- Provenance: Reconstructed from the executed review workflow
- Purpose: Close security-relevant branches and raise both selected services above 80%.
- Resulting files: `AuthServiceTests.cs`, `EventServiceTests.cs`
- Outcome: Accepted; both selected services reached 100% line and branch coverage.

## 9. UAT script generation

- Phase/date: UAT remediation, 2026-07-21
- AI tool: OpenAI Codex
- Prompt text: “Create executable UAT cases for authentication, authorization, events, RSVP, dashboards, uploads, weather, Docker, database persistence, and upload persistence. Include risk, preconditions, data, steps, expected and actual results, status, and evidence.”
- Provenance: Reconstructed from the mentor-review prompt
- Purpose: Replace informal acceptance notes with an auditable manual test plan.
- Resulting files: `UAT-PLAN.md`
- Outcome: Accepted as a plan; all unexecuted manual cases remain `Not Run`.

## 10. Coverage-report troubleshooting

- Phase/date: Evidence generation, 2026-07-21
- AI tool: OpenAI Codex
- Prompt text: “Verify that the newest Cobertura file belongs to the current run, investigate any difference between its branch denominator and ReportGenerator's HTML denominator, and document the discrepancy without changing the numbers.”
- Provenance: Reconstructed from the executed troubleshooting steps
- Purpose: Prevent stale or misleading coverage claims.
- Resulting files: `TESTING.md`
- Outcome: Accepted; Cobertura 21.81% and HTML 22.6% overall branch values are both disclosed.

## 11. ReportGenerator generation

- Phase/date: Evidence generation, 2026-07-21
- AI tool: OpenAI Codex
- Prompt text: “Use the fresh Cobertura XML to generate an HTML report, then verify the index and the `AuthService` and `EventService` class pages exist and contain current values.”
- Provenance: Reconstructed from the executed report command
- Purpose: Produce a human-readable coverage report.
- Resulting files: Generated `CoverageReport/index.html` and class pages
- Outcome: Accepted; generated output remains ignored and reproducible.

## 12. Test review and refactoring

- Phase/date: Final QA review, 2026-07-21
- AI tool: OpenAI Codex
- Prompt text: “Review new tests for behavior focus, accurate terminology, secret safety, deterministic dates, and meaningful mock verification. Preserve controller tests but do not count them as service tests.”
- Provenance: Reconstructed from the mentor-review prompt and final review
- Purpose: Keep the suite maintainable and evidence claims precise.
- Resulting files: `AuthServiceTests.cs`, `EventServiceTests.cs`, `TESTING.md`
- Outcome: Accepted after build and full-suite validation.
