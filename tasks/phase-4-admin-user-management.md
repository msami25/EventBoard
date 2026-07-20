# Gate Phase 4: Admin User Management

## Goal

Complete secure admin user management without reimplementing functionality from Gate Phases 1–3.

Phase 4 must deliver:

- Admin-only user listing
- Promote users to Admin
- Demote admins to User
- Disable user accounts
- Re-enable disabled accounts
- Immediate enforcement of role and account-status changes
- Correct registered-user identities in the admin RSVP table
- Clear separation between My Dashboard and Admin Panel navigation

Do not implement statistics, Docker, weather enhancements, documentation, CI/CD, or unrelated refactoring.

---

## Previous Phases

Assume the following work is already implemented, committed, and passing:

- Phase 1: security hardening, safe DTOs, seeded administrator, database startup and authentication improvements
- Phase 2: authenticated RSVP functionality with Yes, Maybe, and No responses
- Phase 3: My Dashboard with My Events and My RSVPs

Reuse the authentication, authorization, DTO, RSVP, dashboard, repository, service, frontend, and testing patterns already present.

Do not redesign or duplicate previous-phase functionality.

Only modify earlier functionality when a targeted Phase 4 requirement or verified bug requires it.

---

## Scope

Implement only:

1. Admin user listing
2. User role management
3. User account enable/disable management
4. Immediate enforcement of account and role changes
5. The admin RSVP `"Unknown User"` bug fix
6. Admin user-management frontend
7. Required admin route and navbar naming corrections
8. Focused backend and frontend validation
9. Tests directly related to Phase 4

---

## Out of Scope

Do not implement:

- Admin statistics
- Charts
- New reporting features
- Dockerfiles
- Docker Compose
- Deployment changes
- Weather forecast enhancements
- Final README work
- ADRs
- `PROMPTS.md`
- `UAT-PLAN.md`
- `EVIDENCE.md`
- CI/CD
- Broad architecture rewrites
- Unrelated UI redesign
- General cleanup outside modified Phase 4 code

---

## Git Workflow

Before changing any files, run:

```text
git status --short
git branch --show-current
git log -5 --oneline
```

Requirements:

1. Confirm Phase 3 is committed.
2. Confirm the working tree is clean.
3. Do not discard, overwrite, or stash unknown changes automatically.
4. If uncommitted changes exist, stop and report the affected files.
5. Do not work directly on `main`.
6. Do not modify a previous phase branch.

Create and switch to:

```text
feature/gate-phase-4-admin-user-management
```

Confirm the active branch:

```text
git branch --show-current
```

Do not push automatically.

---

## Repository Inspection

Before implementation, inspect all relevant existing files and trace the current behavior.

At minimum, inspect:

### Backend

- User entity/model
- User DTOs
- Authentication controller
- Authentication service
- JWT generation and validation
- Refresh-token handling
- User repository or service
- Existing users controller
- Existing admin controllers
- Role claims
- Authorization configuration
- `AppDbContext`
- EF Core model configuration
- Existing migrations
- RSVP or EventBooking entity
- RSVP creation endpoint
- Admin RSVP query
- RSVP DTOs and projections
- Seeded admin initialization

### Frontend

- Authentication context or state
- Route guards
- Navbar
- User dashboard routes
- Admin routes
- Admin layout
- Existing users page
- Existing RSVP table
- API service or Axios configuration
- Role and token handling
- Error and loading-state patterns

### Tests

- Unit-test conventions
- Integration-test factory
- Authentication test handler
- Real JWT test support
- Existing user/auth tests
- Existing RSVP tests
- Database setup and seed patterns

Before modifying code, provide a concise implementation plan containing:

- Current admin user-management behavior
- Missing admin operations
- Current user role and account-status fields
- Current stale-token behavior
- Whether a migration is needed
- Root cause of the `"Unknown User"` RSVP display
- Endpoints to add or modify
- DTOs to add or modify
- Frontend files requiring changes
- Tests to add
- Security and compatibility concerns

Proceed after reporting the plan unless a major architectural conflict is found.

---

## Required Route Structure

Preserve and standardize this route structure:

```text
/                     → Public Events
/dashboard            → My Dashboard
/admin                 → Admin Dashboard
/admin/users           → User Management
/admin/events          → Event Management
```

Do not move My Dashboard into the admin area.

Admins are authenticated users, so they may access both `/dashboard` and `/admin`.

Normal users must not be allowed to access admin routes.

---

## Required Navbar Labels

### Anonymous visitor

```text
Events | Login | Register
```

### Authenticated normal user

```text
Events | My Dashboard | Logout
```

### Authenticated administrator

```text
Events | My Dashboard | Admin Panel | Logout
```

Requirements:

- Never show two links both named `Dashboard`.
- The regular dashboard link must be named `My Dashboard`.
- The admin link must be named `Admin Panel`.
- Normal users must not see `Admin Panel`.
- Anonymous users opening protected routes must be redirected to login consistently.
- Normal users opening admin routes must be denied or redirected consistently.
- Server-side authorization remains the security boundary.

---

## Admin User Management Backend

Inspect existing project conventions before choosing controller and service locations.

Create or refine dedicated admin-only operations.

Preferred endpoints:

```http
GET   /api/admin/users
PATCH /api/admin/users/{id}/role
PATCH /api/admin/users/{id}/status
```

Equivalent routes are acceptable only when they consistently match the existing API structure.

All administrative endpoints must require:

```csharp
[Authorize(Roles = "Admin")]
```

Do not rely on frontend visibility for security.

Do not implement a generic endpoint that accepts and replaces an entire User entity.

Use explicit request models for role and status changes.

Use asynchronous EF Core operations.

Return safe, consistent HTTP responses.

---

## Admin User List

The admin user list should return only safe information.

A response DTO may include:

- `Id`
- `UserName`
- `Email`
- `Role`
- `IsDisabled`
- `CreatedAt`, only if already available and useful

Never expose:

- `PasswordHash`
- Refresh tokens
- Token hashes
- Security stamps
- Authentication versions unless required internally
- Internal navigation properties
- Full entity graphs
- Unnecessary authentication metadata

Requirements:

1. Use response DTOs or projections.
2. Return a logical order, such as username or email ascending.
3. Return an empty collection when there are no matching users.
4. Do not serialize User entities directly.
5. Preserve safe response patterns introduced in Phase 1.

---

## Promote and Demote Users

Support only these application roles:

```text
User
Admin
```

Requirements:

1. Validate the requested role.
2. Reject null, empty, malformed, or unsupported role values.
3. Keep role casing and naming consistent with existing authorization attributes.
4. Return `404 Not Found` when the target user does not exist.
5. Persist the role change immediately.
6. Return a safe user DTO after a successful update.
7. Do not allow password or unrelated fields to be changed through the role endpoint.
8. Do not require the client to submit the complete User entity.
9. Treat repeated requests safely, such as promoting an existing admin.
10. Provide a clear `400 Bad Request` or `409 Conflict` for prohibited operations.

### Last-admin protection

The application must never end up with zero enabled administrators.

Prevent:

- Demoting the final enabled Admin
- Disabling the final enabled Admin
- Any combined role/status change that leaves no enabled Admin

At minimum:

- An administrator cannot demote themselves when they are the only enabled Admin.
- An administrator cannot disable themselves when they are the only enabled Admin.
- Protection must be enforced in backend business logic, not only in the UI.

---

## Enable and Disable Users

Inspect whether an account-status property already exists.

Preferred field:

```csharp
IsDisabled
```

If an equivalent field already exists, reuse it consistently.

If no status field exists:

1. Add one focused schema change.
2. Create one minimal EF Core migration.
3. Use a safe default that keeps existing accounts enabled.
4. Use a clear migration name, such as:

```text
AddUserDisabledStatus
```

Requirements:

- Admin can disable a normal account.
- Admin can re-enable a disabled account.
- Disabling must not delete the user.
- Preserve the user’s events, RSVPs, and history.
- Disabled users cannot log in.
- Disabled users cannot refresh access tokens.
- Disabled users should not continue using stale authenticated access longer than reasonably allowed by the existing architecture.
- Re-enabling should permit authentication again, subject to normal credential checks.
- Last-enabled-admin protections must apply.

Return safe DTOs after successful changes.

---

## Immediate Authentication Enforcement

The gate requirement expects role and account-status changes to take effect immediately.

Inspect whether previous phases already introduced:

- Token versioning
- Authentication version
- Security stamp
- Session version
- Database-backed JWT validation
- Revocation or blacklist support

Reuse the existing mechanism where available.

If no suitable mechanism exists, implement the smallest reliable solution compatible with the current architecture.

A suitable solution may use a version field stored on the user and included in JWT claims.

On relevant changes, invalidate stale authorization, including when:

- A user is promoted
- An admin is demoted
- A user is disabled
- Authentication validity otherwise changes

Authenticated request validation should confirm, where supported by the existing architecture:

- User still exists
- User is not disabled
- Token/session version is current
- Claimed role is still valid

Refresh-token validation must confirm:

- User exists
- User is enabled
- Refresh token is valid
- Refresh token has not been revoked
- Authentication version is current

Do not redesign the entire authentication system.

Do not weaken token validation to simplify tests.

---

## Fix the Admin RSVP `"Unknown User"` Bug

The admin RSVP table currently displays:

```text
Unknown User
```

for records created by authenticated users.

Do not solve this by merely changing or removing the fallback text.

Trace the complete data flow and fix the underlying cause.

Inspect:

- RSVP request handling
- Authenticated user claim extraction
- User ID claim type
- RSVP/EventBooking creation
- `UserId` persistence
- User navigation-property configuration
- Existing database rows
- EF Core query loading
- `Include` usage
- DTO projection
- Backend property names
- JSON serialization names
- Frontend API mapping
- Frontend table rendering

Determine whether the cause is:

- Missing `UserId` during RSVP creation
- Incorrect JWT claim parsing
- Incorrect entity relationship
- Missing navigation loading
- Missing DTO projection fields
- Frontend property-name mismatch
- Historical orphaned records
- Another verified cause

Report the actual root cause in the final summary.

### Required behavior

For every new RSVP created by an authenticated user:

- The authenticated user’s ID must be derived server-side.
- The correct `UserId` must be stored.
- The client must not be allowed to submit another user’s ID.
- The admin RSVP response must contain safe user display fields.

A safe admin RSVP DTO may include:

- RSVP ID
- Event ID
- Event title
- User ID
- User name
- User email
- RSVP status
- Response timestamp

Use a DTO projection where practical.

Do not serialize the full User entity.

### Frontend display priority

Display the best available identity in this order:

1. `UserName`
2. `Email`
3. `Unknown User` only for genuinely orphaned historical records

Do not fabricate users for orphaned records.

Do not expose sensitive user information.

---

## Admin Users Frontend

Preserve and extend the existing admin layout rather than rebuilding the entire admin panel.

The user-management page must display:

- User name
- Email
- Current role
- Enabled or disabled status
- Relevant actions

Required actions:

- Promote to Admin
- Demote to User
- Disable
- Enable

Requirements:

1. Show only actions relevant to the user’s current role and status.
2. Disable action buttons while a request is running.
3. Prevent duplicate submissions.
4. Confirm disruptive actions, particularly demotion and disabling.
5. Display useful API error messages.
6. Display success feedback.
7. Update the affected row after a successful response without requiring a browser refresh.
8. Handle loading state.
9. Handle empty state.
10. Handle failed API requests.
11. Do not expose password or token controls.
12. Do not add generic user editing beyond Phase 4 scope.
13. Preserve the project’s existing UI and component patterns.

The UI may disable an operation that is obviously prohibited, but the backend must independently enforce all safeguards.

---

## Admin RSVP Frontend

Update the existing admin RSVP table to use the corrected backend DTO fields.

Display:

- Event title
- User name or email
- RSVP status: Yes, Maybe, or No
- Response date or timestamp
- RSVP ID only if useful within the existing design

Preserve existing status badges when possible.

Do not display `Unknown User` when valid user information is returned.

Handle genuine orphaned legacy rows without crashing.

---

## Authorization and Security Requirements

Verify all of the following:

1. Every user-management endpoint requires the Admin role.
2. Anonymous callers receive `401 Unauthorized`.
3. Authenticated non-admin callers receive `403 Forbidden`.
4. Role changes cannot alter arbitrary User fields.
5. Status changes cannot alter arbitrary User fields.
6. Disabled users cannot log in.
7. Disabled users cannot refresh tokens.
8. Disabled users cannot continue using invalid stale authorization.
9. Demoted admins cannot retain admin access through stale authorization.
10. The final enabled admin cannot be demoted.
11. The final enabled admin cannot be disabled.
12. User-list responses exclude sensitive fields.
13. RSVP admin responses exclude sensitive fields.
14. RSVP ownership is derived from the authenticated user.
15. Frontend route hiding is not treated as authorization.
16. Existing public APIs and My Dashboard behavior remain intact.

---

## Database Tasks

Only modify the database when Phase 4 requires it.

A migration may be required for fields such as:

- `IsDisabled`
- Authentication/token version

Before creating a migration:

1. Confirm the equivalent field does not already exist.
2. Inspect all existing migrations.
3. Avoid duplicate or conflicting schema changes.
4. Keep the migration limited to Phase 4.
5. Use safe defaults for existing records.

After creating a migration, report:

- Migration name
- Files created
- Columns added or modified
- Default values
- Reason for each change

Do not redesign identity storage.

---

## Tests Required

Add focused Phase 4 tests using existing test conventions.

Do not duplicate tests already provided by previous phases unless modification is necessary for new behavior.

At minimum, cover:

### Admin user listing

1. Admin can list users.
2. User-list response contains expected safe fields.
3. User-list response excludes `PasswordHash`.
4. User-list response excludes refresh-token data.
5. Anonymous caller receives `401`.
6. Normal authenticated user receives `403`.

### Role management

7. Admin can promote a User to Admin.
8. Admin can demote an Admin to User.
9. Unsupported role values are rejected.
10. Missing target user returns `404`.
11. Final enabled Admin cannot be demoted.
12. Role change persists.
13. Stale authorization is invalidated or rejected according to the implemented mechanism.

### Status management

14. Admin can disable an enabled user.
15. Admin can enable a disabled user.
16. Missing target user returns `404`.
17. Final enabled Admin cannot be disabled.
18. Disabled user cannot log in.
19. Disabled user cannot refresh an access token.
20. Re-enabled user can authenticate again.
21. Status change persists.
22. Existing user history remains associated.

### RSVP identity

23. RSVP creation stores the authenticated user’s ID.
24. Client cannot assign another user’s identity during RSVP creation.
25. Admin RSVP response returns the associated username where available.
26. Admin RSVP response returns email when username is unavailable.
27. Orphaned historical RSVP records use the fallback safely.
28. RSVP response excludes sensitive user fields.
29. The frontend property names match the backend response contract where frontend tests exist.

Use actual authentication behavior for tests involving:

- Disabled login
- Refresh-token rejection
- Token-version invalidation
- Role invalidation

Do not use a permissive fake authentication handler where it would hide the behavior being tested.

---

## Validation Commands

Run all commands from the repository root.

```text
git status --short
git branch --show-current
dotnet build backend/EventBoard.Api.csproj
dotnet test EventBoard.Tests/EventBoard.Tests.csproj
npm run build --prefix event-board-frontend
```

If the repository has a solution-level build command that is already standard, it may also be run, but the commands above remain required.

Do not claim a command passed unless it was executed.

Do not suppress tests merely to obtain a passing result.

Do not ignore failures caused by Phase 4.

---

## Manual Verification

Provide exact manual verification steps and results for the following scenarios.

### Scenario A: Admin navigation

1. Start the backend and frontend.
2. Log in using the seeded administrator.
3. Verify the navbar shows:

```text
Events | My Dashboard | Admin Panel | Logout
```

4. Open `/dashboard`.
5. Confirm My Dashboard is displayed.
6. Open `/admin`.
7. Confirm Admin Dashboard is displayed.
8. Open `/admin/users`.
9. Confirm User Management is displayed.
10. Verify no two links are both named `Dashboard`.

### Scenario B: Normal-user navigation and authorization

1. Log in as a normal user.
2. Verify the navbar shows:

```text
Events | My Dashboard | Logout
```

3. Confirm `Admin Panel` is not displayed.
4. Open `/dashboard`.
5. Confirm My Dashboard is accessible.
6. Attempt to open `/admin/users` manually.
7. Confirm access is denied or redirected consistently.
8. Call the admin users API as the normal user.
9. Confirm `403 Forbidden`.

### Scenario C: Role promotion

1. Log in as the seeded administrator.
2. Open User Management.
3. Promote a normal user to Admin.
4. Confirm the row updates.
5. Confirm success feedback is shown.
6. Authenticate again as the promoted user if required.
7. Confirm the promoted user can access admin functionality.
8. Confirm stale credentials do not produce incorrect old-role behavior.

### Scenario D: Role demotion

1. Demote a non-final administrator to User.
2. Confirm the row updates.
3. Confirm the demoted user loses admin access.
4. Attempt to demote the final enabled administrator.
5. Confirm the operation is rejected clearly.

### Scenario E: Disable and enable

1. Disable a normal user.
2. Confirm the row displays disabled status.
3. Attempt to log in as the disabled user.
4. Confirm login is rejected.
5. Attempt refresh-token use.
6. Confirm refresh is rejected.
7. Re-enable the user.
8. Confirm the row updates.
9. Confirm the user can log in again.
10. Attempt to disable the final enabled administrator.
11. Confirm the operation is rejected.

### Scenario F: RSVP identity display

1. Log in as a registered normal user.
2. RSVP Yes, Maybe, or No to an event.
3. Log in as an administrator.
4. Open the admin RSVP list.
5. Confirm the registered username is displayed.
6. If no username exists, confirm email is displayed.
7. Confirm `Unknown User` appears only for genuinely orphaned records.
8. Confirm no password or token information appears in the response or UI.

---

## Expected Deliverables

Phase 4 must produce:

- Secure admin user-list API
- Explicit promote/demote operations
- Explicit enable/disable operations
- Last-enabled-admin safeguards
- Immediate role/status enforcement
- Correct disabled-user login behavior
- Correct disabled-user refresh-token behavior
- Correct admin RSVP user identity
- Admin user-management UI
- Correct route and navbar labels
- Focused backend tests
- Required migration only when necessary
- Successful backend build
- Successful test run
- Successful frontend build
- Manual verification instructions and results
- Changed-file summary
- Endpoint and DTO summary
- Root-cause report for the RSVP bug

---

## Final Report

After implementation, report:

1. Active branch name
2. Concise implementation summary
3. Actual root cause of the `"Unknown User"` issue
4. Every created or modified file
5. Endpoints added or modified
6. Request DTOs added or modified
7. Response DTOs added or modified
8. Authentication or token-validation changes
9. Database migration details
10. Tests added or modified
11. Backend build result
12. Test result, including passed and failed counts
13. Frontend build result
14. Manual verification status
15. Remaining warnings or limitations
16. `git diff --stat` summary
17. Final `git status --short`

Do not hide failures or claim unexecuted verification.

---

## Commit Rules

Commit only when:

- Backend build passes
- Required tests pass
- Frontend build passes
- Phase 4 behavior has been reviewed
- No unrelated files are included

Before committing:

```text
git diff
git diff --stat
git status --short
```

Stage only Phase 4 files.

Exclude:

- Build output
- Test result folders
- Coverage artifacts unless explicitly required
- Local secrets
- Environment-specific files
- Unrelated modifications

Use this commit message:

```text
feat: add admin user management
```

Do not push.

If any required build or test fails:

- Do not commit.
- Report the exact failure.
- Fix failures caused by Phase 4.
- Do not disable or remove tests merely to make the run pass.

---

## Success Criteria

Phase 4 is complete only when:

- Authorized administrators can list users.
- Administrators can safely promote and demote users.
- Administrators can safely disable and enable users.
- The system cannot lose its final enabled administrator.
- Role changes are enforced without unsafe stale privileges.
- Disabled users cannot log in or refresh authentication.
- Non-admin users cannot access admin user-management APIs.
- RSVP records display the correct registered-user identity.
- Sensitive user information is never exposed.
- My Dashboard and Admin Panel are clearly separated.
- Existing public events, RSVP functionality, authentication, and My Dashboard remain passing.
- Backend build, tests, and frontend build succeed.
- Only Phase 4 changes are committed.