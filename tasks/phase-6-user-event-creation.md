# Gate Phase 6: User Event Creation

## Goal

Allow an authenticated regular user to create a new event with a title, description, date, location, category, and uploaded image so that it becomes visible to other users.

This phase must complete the user story:

> As a User, I want to create a new event with a title, description, date, location, and an uploaded image so that others can see it.

Do not restrict event creation only to administrators unless the official acceptance criteria explicitly require that restriction.

---

## Previous Phases

Assume Gate Phases 1–5 are committed and passing:

- Phase 1: Security and authentication
- Phase 2: RSVP
- Phase 3: User Dashboard
- Phase 4: Admin User Management
- Phase 5: Admin Statistics

Reuse existing authentication, event, upload, DTO, service, frontend, and testing patterns.

Do not redesign completed functionality.

---

## Scope

Implement only:

- Authenticated user event creation
- Event creation form
- Secure image upload
- Server-side ownership assignment
- Validation
- New event visibility
- My Events integration
- Focused tests

---

## Out of Scope

Do not implement:

- Docker
- Deployment
- Final documentation
- Statistics changes
- Admin user-management changes
- RSVP redesign
- Weather redesign
- General admin-panel redesign
- User event editing or deletion unless explicitly required by existing acceptance criteria
- Unrelated refactoring

---

## Git Workflow

Before making changes, run:

```text
git status --short
git branch --show-current
git log -5 --oneline
```

Requirements:

1. Confirm Phase 5 is committed.
2. Confirm the working tree is clean.
3. Do not discard, restore, or overwrite unknown changes.
4. If uncommitted changes exist, stop and report them.
5. Do not work directly on `main` or a previous phase branch.

Create and switch to:

```text
feature/gate-phase-6-user-event-creation
```

Confirm:

```text
git branch --show-current
```

Do not push automatically.

---

## Repository Inspection

Before implementation, inspect:

### Backend

- Event entity
- Event DTOs
- Events controller
- Event service and repository
- Event creation endpoint
- Current Admin authorization restrictions
- User and Organizer relationships
- Authentication claims
- Category entity and endpoints
- File-storage service
- Upload validation
- Static-file middleware
- Database migrations
- My Events query
- Existing event tests

### Frontend

- Event-list page
- Event-detail page
- My Dashboard
- My Events section
- Existing admin event form
- Existing image-upload controls
- Authentication context
- Protected routes
- API client
- Navbar
- Validation/error patterns

Before modifying code, report:

- Current event creation behavior
- Which roles can currently create events
- Whether the backend already accepts multipart form data
- How event ownership is currently assigned
- Whether uploaded images are already validated securely
- Which existing admin form or components can be safely reused
- Files that require changes
- Tests required
- Security and compatibility risks

Proceed after presenting the plan unless a major conflict is found.

---

## Authorization Requirements

Event creation must require an authenticated account.

Anonymous users must receive:

```text
401 Unauthorized
```

Both normal users and administrators may create events unless the official requirements state otherwise.

Do not rely only on frontend route protection.

The backend must derive the creator’s identity from the authenticated token.

Never trust a client-submitted:

- User ID
- Organizer ID
- Creator ID
- Owner ID

The user must not be able to create an event on behalf of another account.

---

## Event Creation API

Inspect the current endpoint before adding a duplicate.

Preferred route:

```http
POST /api/events
```

Reuse the existing route if it already exists.

The request must support:

- Title
- Description
- Date and time
- Location
- Category where required by the existing model
- Uploaded image

Use:

```text
multipart/form-data
```

when an image is uploaded with the event request.

Use a dedicated creation request model rather than accepting the Event entity directly.

A request DTO may contain:

```text
Title
Description
Date
Location
CategoryId
Image
```

Use the actual project naming conventions.

---

## Required Event Fields

At minimum validate:

### Title

- Required
- Trimmed
- Reasonable maximum length
- Cannot contain only whitespace

### Description

- Required if mandated by the current model or acceptance criteria
- Trimmed
- Reasonable maximum length

### Date

- Required
- Valid date and time
- Must follow the project’s existing future-date rule
- Reject invalid or unreasonable values

### Location

- Required
- Trimmed
- Reasonable maximum length

### Category

- Required only if the existing event model requires it
- Referenced category must exist
- Return a safe validation response when invalid

### Image

- Required if the acceptance criterion explicitly requires an uploaded image
- Otherwise optional, but handled consistently
- Must pass all file-security checks

Return consistent validation responses without exposing internal exceptions.

---

## Event Ownership

The new event must be associated with the currently authenticated user.

Inspect whether ownership is represented by:

- `UserId`
- `OrganizerId`
- Another existing field

Reuse the implemented relationship.

Requirements:

1. Read the current user ID from trusted JWT claims.
2. Confirm the user exists.
3. Confirm the user is enabled.
4. Assign the authenticated user as the event creator or organizer.
5. Ignore or reject client-supplied ownership identifiers.
6. Persist ownership with the event.
7. Ensure the event appears in that user’s My Events section.
8. Do not create duplicate User or Organizer records unnecessarily.

If the project uses a separate Organizer entity, follow the current architecture without inventing an incompatible ownership model.

---

## Secure Image Upload

Reuse the existing file-storage service and security controls.

Do not create a second unrelated upload system.

At minimum enforce:

- Allowed image extensions
- Allowed MIME/content types where implemented
- Maximum file size
- Generated server-side filename
- No use of original filename as the stored filename
- Path traversal protection
- Upload-directory containment
- Writable upload directory
- Safe public image URL
- Rejection of empty or malformed files

Recommended allowed formats:

```text
.jpg
.jpeg
.png
.webp
```

Use the project’s existing approved formats if they differ.

Do not accept executable or arbitrary files.

Do not store the client’s absolute path.

If event persistence fails after saving a new image, remove the newly uploaded file where practical to avoid orphaned files.

Do not delete shared or pre-existing images accidentally.

---

## Backend Behavior

On successful creation:

1. Validate the request.
2. Resolve the authenticated user.
3. Validate the category where applicable.
4. Securely save the image.
5. Create the event.
6. Assign ownership.
7. Save the database record.
8. Return a safe event response DTO.
9. Return an appropriate success status, preferably:

```text
201 Created
```

10. Include a location header where consistent with current API patterns.

The response should contain only safe event and creator information.

Do not serialize full User, Organizer, or Category entity graphs.

---

## Public Visibility

After creation, the event should become visible through the existing public event-list and event-detail APIs, subject to any existing publication rules.

Verify:

- The new event appears on `/`.
- The event detail page opens.
- The uploaded image renders.
- The event displays title, description, date, and location.
- The event appears under My Events for its creator.

Do not create a separate isolated event collection for user-created events.

---

## Frontend Route and Navigation

Add a protected event-creation route.

Preferred route:

```text
/events/create
```

Add an appropriate navigation action for authenticated users, such as:

```text
Create Event
```

Recommended authenticated navbar:

```text
Events | Create Event | My Dashboard | Logout
```

Recommended admin navbar:

```text
Events | Create Event | My Dashboard | Admin Panel | Logout
```

Anonymous users must not see the Create Event link.

If the existing design uses a button on the Events page or My Dashboard instead of a navbar link, reuse that pattern consistently.

Do not create duplicate navigation actions unnecessarily.

---

## Event Creation Frontend

Create or adapt a form containing:

- Title
- Description
- Date/time
- Location
- Category, where required
- Image picker
- Submit button
- Cancel or Back action

Requirements:

1. Use a protected route.
2. Use `FormData`.
3. Do not manually set an incorrect JSON content type for multipart requests.
4. Show selected filename or image preview where practical.
5. Validate required fields before submission.
6. Display server validation errors.
7. Disable submission while processing.
8. Prevent duplicate submissions.
9. Show useful success feedback.
10. Redirect to the created event detail page or My Dashboard after success.
11. Preserve entered data when a recoverable validation failure occurs.
12. Use existing styling and component conventions.
13. Make the form responsive.
14. Do not expose creator/organizer ID inputs.

Reuse the admin event form where safe, but do not couple normal-user creation to an admin-only route or authorization check.

---

## My Dashboard Integration

After successful creation:

- The new event must appear in My Events.
- Display the title, date, location, category, and image according to the existing dashboard design.
- Do not require a manual database edit or administrator approval unless the official requirements specify approval.
- Ensure ownership filtering remains server-side.

Do not return another user’s events.

---

## Error Handling

Handle:

- Anonymous request
- Disabled user
- Missing title
- Missing date
- Invalid date
- Missing location
- Invalid category
- Missing required image
- Unsupported extension
- Invalid content type
- Oversized file
- File-storage failure
- Database failure
- Duplicate submission
- Unexpected API failure

Use safe messages.

Do not expose:

- Stack traces
- Filesystem paths
- Connection strings
- Internal exception details
- Security configuration

Clean up a newly saved image if subsequent event creation fails where practical.

---

## Tests Required

Add focused Phase 6 tests.

Do not duplicate previous tests unless they need extension for normal-user creation.

At minimum cover:

### Authorization

1. Authenticated normal user can create an event.
2. Authenticated Admin can create an event.
3. Anonymous user receives `401`.
4. Disabled user cannot create an event.
5. Normal user does not need the Admin role.

### Ownership

6. Created event stores the authenticated user’s ownership.
7. Client cannot create an event for another user.
8. Client-supplied creator or organizer identifiers are ignored or rejected.
9. Created event appears in the creator’s My Events response.
10. Created event does not appear in another user’s My Events response.

### Validation

11. Missing title is rejected.
12. Whitespace-only title is rejected.
13. Missing date is rejected.
14. Invalid date is rejected.
15. Missing location is rejected.
16. Invalid category is rejected where applicable.

### Image security

17. Valid image upload succeeds.
18. Unsupported extension is rejected.
19. Invalid MIME/content type is rejected where supported.
20. Oversized image is rejected.
21. Stored filename is generated server-side.
22. Path traversal filename cannot escape the upload directory.
23. Event failure does not leave an avoidable orphaned new image.

### Result

24. Successful response contains safe fields.
25. Successful creation returns the expected status.
26. Created event appears in the public event list.
27. Created event can be retrieved by ID.
28. Sensitive user fields are not serialized.

Use existing test helpers and file-storage test patterns.

---

## Validation Commands

Run from the repository root:

```text
git status --short
git branch --show-current
dotnet build backend/EventBoard.Api.csproj
dotnet test EventBoard.Tests/EventBoard.Tests.csproj
npm run build --prefix event-board-frontend
```

Do not claim success unless the command was executed.

Do not suppress tests to obtain a passing result.

---

## Manual Verification

### Scenario A: Anonymous visitor

1. Open the application while logged out.
2. Confirm Create Event is not visible.
3. Attempt to open `/events/create`.
4. Confirm redirection to login.
5. Call the event-creation API anonymously.
6. Confirm `401 Unauthorized`.

### Scenario B: Normal-user event creation

1. Register or log in as a normal user.
2. Confirm Create Event is visible.
3. Open the event form.
4. Enter:
   - Title
   - Description
   - Future date
   - Location
   - Category, if required
   - Valid image
5. Submit.
6. Confirm success feedback.
7. Confirm navigation to the event or dashboard.
8. Confirm the event appears publicly.
9. Confirm the image renders.
10. Confirm the event appears in My Events.

### Scenario C: Validation

1. Submit an empty form.
2. Confirm required-field errors.
3. Submit an invalid date.
4. Confirm rejection.
5. Upload an unsupported file.
6. Confirm rejection.
7. Upload an oversized image.
8. Confirm rejection.

### Scenario D: Ownership security

1. Inspect the request.
2. Confirm no editable owner ID is required.
3. Attempt to add another user’s ID manually.
4. Confirm the backend still assigns or preserves the authenticated user.
5. Log in as another user.
6. Confirm the event is not shown in that user’s My Events.

### Scenario E: Existing behavior

1. Confirm RSVP still works.
2. Confirm My Dashboard still works.
3. Confirm Admin Panel still works.
4. Confirm Admin Statistics still work.
5. Confirm admin event management still works.

---

## Expected Deliverables

Phase 6 must produce:

- Authenticated normal-user event creation
- Secure multipart API behavior
- Server-assigned event ownership
- Secure uploaded-image handling
- Protected event-creation form
- Create Event navigation
- Public event visibility
- My Events integration
- Focused tests
- Successful backend build
- Successful test run
- Successful frontend build
- Manual verification steps and results

---

## Final Report

After implementation, report:

1. Active branch
2. Current event-creation behavior before the change
3. Every created or modified file
4. Endpoint added or modified
5. Request DTOs added or modified
6. Response DTOs added or modified
7. Authorization changes
8. Ownership-assignment behavior
9. File-security controls
10. Frontend route and navigation changes
11. My Events integration
12. Tests added or modified
13. Backend build result
14. Test result with passed and failed counts
15. Frontend build result
16. Manual verification result
17. Remaining warnings or limitations
18. `git diff --stat`
19. Final `git status --short`

Do not claim verification that was not performed.

---

## Commit Rules

Commit only when:

- Backend build passes
- Required tests pass
- Frontend build passes
- Normal-user event creation is verified
- Existing phases remain passing
- No unrelated files are included

Before committing:

```text
git diff
git diff --stat
git status --short
```

Stage only Phase 6 files.

Exclude:

- Build output
- Test-result folders
- Coverage artifacts unless required
- Uploaded test images
- Local environment files
- Secrets
- Unrelated modifications

Use:

```text
feat: allow users to create events
```

Do not push.

If required validation fails:

- Do not commit.
- Report the exact failure.
- Fix only failures caused by Phase 6.
- Do not remove or weaken tests merely to obtain a passing result.

---

## Success Criteria

Phase 6 is complete only when:

- An authenticated normal user can create an event.
- The event contains title, description, date, location, and an uploaded image.
- Ownership is assigned from the authenticated token.
- Users cannot create events on behalf of another user.
- Invalid or unsafe image files are rejected.
- The event appears in the public event listing.
- The event appears in the creator’s My Events section.
- Anonymous and disabled accounts cannot create events.
- Existing RSVP, dashboard, admin-management, and statistics behavior remains passing.
- Backend build, tests, and frontend build succeed.
- Only Phase 6 changes are committed.