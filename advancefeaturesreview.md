Act as a senior full-stack .NET and React reviewer.
Create a new branch first 
Audit the current Event Board repository against the mentor feedback below. First inspect and prove whether each issue still exists. Do not edit immediately. After the audit, implement every confirmed issue with the smallest maintainable changes, preserving existing routes and behavior unless the review explicitly requires removal.

Mentor feedback:

1. Admin dashboard has number cards only and no booking analytics chart.
2. Backend already exposes GET /api/Reports/booking-tallies, but the frontend does not call it.
3. There is no written file-upload security review.
4. Upload-size validation happens too late because file.Length is checked after buffering.
5. Old event images are not deleted when replaced.
6. Weather description does not render because frontend reads weather.condition while API returns description.
7. Weather icon is fetched but never used.
8. POST /api/Users stores an unhashed password and bypasses AuthService.
9. POST /api/Users must be removed because registration already exists.

==================================================
STAGE 1 — AUDIT ONLY
==================================================

Inspect at minimum:

Frontend:
- package.json
- admin dashboard components
- chart-related dependencies
- services/API client files
- WeatherWidget.jsx
- event detail page
- any existing reusable chart component

Backend:
- ReportsController
- booking tallies DTO/model
- EventsController upload action
- file storage service
- old image replacement logic
- UsersController
- AuthController
- AuthService
- User entity
- backend/docs
- existing upload validation documentation
- Program.cs form options if configured
- tests for uploads, users, reports, and weather

For each mentor finding, report:

- Present / already fixed / partially fixed
- Exact file and method/component
- Evidence from current code
- Severity
- Root cause
- Planned fix

Do not implement until this audit summary is shown.

==================================================
STAGE 2 — IMPLEMENT CONFIRMED ISSUES
==================================================

A. BOOKING ANALYTICS BAR CHART

Add one simple booking analytics bar chart to the admin dashboard using:

GET /api/Reports/booking-tallies

Requirements:

- Reuse the existing authenticated API client.
- Do not duplicate token handling.
- Fetch data when the admin dashboard loads.
- Handle loading, empty, error, 401, and 403 states.
- Preserve the existing statistics cards.
- Display a responsive bar chart showing event title/name against booking count.
- Use a lightweight established React charting library if none exists, such as Recharts.
- Add only the required dependency.
- Do not create a custom canvas chart unless there is a strong reason.
- The chart must resize correctly on desktop and mobile.
- Long event names should remain readable through truncation, tooltip, angled labels, or a horizontal layout.
- Confirm the endpoint response property names before mapping.
- Do not hardcode sample data.
- Do not expose the chart to non-admin users.

Validate:

- npm install succeeds
- npm run build succeeds
- chart loads with real backend data
- empty response renders a useful empty state
- no console errors

B. FILE-UPLOAD SECURITY REVIEW DOCUMENT

Create a short focused document such as:

backend/docs/FILE_UPLOAD_SECURITY_REVIEW.md

Do not reuse the registration security document.

Document the actual implementation only.

Include:

1. Upload endpoint and authorization
2. Allowed file extensions
3. Allowed MIME types
4. Magic-byte/content-signature checks
5. Maximum file size
6. GUID-generated filenames
7. Path-traversal protections
8. Storage location
9. Static-file exposure
10. Replacement/deletion behavior
11. What is not checked
12. Remaining risks
13. Recommended future improvements

Explicitly distinguish:

- Implemented controls
- Not implemented
- Known limitations

Possible residual risks to assess:

- malware scanning
- image decompression bombs
- polyglot files
- corrupted images
- metadata/privacy leakage
- storage exhaustion
- rate limiting
- orphan cleanup
- authorization around image replacement
- public static-file access
- content moderation

Do not claim antivirus scanning or image re-encoding unless it exists.

C. EARLY REQUEST-SIZE ENFORCEMENT

Audit the upload action and add framework-level request limits so oversized uploads are rejected before normal action processing.

Use appropriate attributes on the upload action, for example:

[RequestSizeLimit(...)]
[RequestFormLimits(MultipartBodyLengthLimit = ...)]

Requirements:

- Use one clearly defined size constant where practical.
- Keep the existing service-level file.Length validation as defense in depth.
- Ensure the request limit is slightly aligned with the intended maximum file size and multipart overhead.
- Do not set an unlimited global request body.
- Return an understandable response for oversized requests where the framework allows it.
- Preserve multipart/form-data Swagger support.
- Confirm the limit applies to the actual upload route.

Also inspect whether FormOptions or Kestrel limits conflict with the action-level attributes.

D. DELETE PREVIOUS IMAGE WHEN REPLACED

Trace the current image replacement flow.

When a new image is successfully uploaded:

- Capture the existing stored image path before overwriting it.
- Save the new file securely.
- Update the event record.
- Delete the old local file only after the new file and database update succeed.
- Never delete the newly uploaded file accidentally.
- Prevent path traversal when resolving the old path.
- Delete only files inside the configured uploads directory.
- Ignore missing old files safely.
- Log failures without leaking physical paths.
- Decide and document behavior if database update succeeds but old-file deletion fails.

Prefer centralizing deletion in the file-storage service with a method such as:

DeleteAsync(string? relativePath)

Do not place raw filesystem logic in the controller if a storage service already exists.

Also inspect event deletion:

- If deleting an event should delete its image, implement it if consistent with current scope.
- Otherwise document it as known behavior.

Add tests for:

- replacing an image deletes the previous file
- replacing an image does not delete files outside uploads
- missing old file does not fail the request
- failed new upload does not delete the old image

E. FIX WEATHER DESCRIPTION AND ICON

Inspect the actual API response shape from:

GET /api/Events/{id}/weather

Confirm property names and casing.

Correct WeatherWidget.jsx so it uses the API contract. For example:

- use weather.description rather than weather.condition if that is the returned property
- use the icon value if valid and available
- construct the icon URL only according to the provider’s documented format or use a backend-provided URL
- include useful alt text
- provide a fallback when icon is missing
- avoid broken image placeholders
- preserve the existing unavailable-weather fallback message

Check the running application and verify:

- description appears
- icon appears if supplied
- no undefined values are rendered
- unavailable weather still displays gracefully
- no browser console errors

Do not change the backend contract merely to match a frontend typo unless there is a stronger contract reason.

F. REMOVE INSECURE POST /api/Users

Audit whether any UsersController still exposes POST /api/Users or equivalent.

If present:

- remove the action completely
- do not merely add hashing inside it
- registration must remain only under AuthController
- remove request models used only by that endpoint
- remove frontend calls to it, if any
- update tests and Swagger expectations
- confirm normal registration still performs:
  - password hashing
  - duplicate-email validation
  - safe default role assignment
  - no caller-controlled Admin role

Also verify no alternative endpoint directly accepts a User entity for account creation.

Expected outcome:

- POST /api/Users is absent from Swagger
- calling it returns 404 or 405
- POST /api/Auth/register continues working
- stored passwords are hashed
- duplicate email is rejected
- public registration cannot choose Admin role

==================================================
TESTS
==================================================

Add or update automated tests covering:

Booking chart/backend contract:
- booking tallies endpoint response mapping is understood
- frontend mapping logic is testable where frontend tests exist
- no fabricated chart data

Upload:
- oversized multipart request rejected
- valid upload accepted
- invalid extension rejected
- invalid MIME rejected
- invalid magic bytes rejected
- old image deleted on replacement
- missing old image handled safely
- path traversal cannot delete arbitrary files

Weather:
- description field renders
- icon renders or safely falls back
- unavailable response renders message

Users:
- POST /api/Users is absent
- registration hashes password
- duplicate email rejected
- registration cannot assign Admin role

Run:

dotnet build backend/EventBoard.Api.csproj
dotnet test EventBoard.Tests/EventBoard.Tests.csproj
npm run build --prefix event-board-frontend

Run frontend tests too if configured.

Do not claim success while tests fail.

==================================================
MANUAL VERIFICATION
==================================================

Provide exact manual steps for:

1. Log in as admin.
2. Open admin dashboard.
3. Confirm number cards still appear.
4. Confirm booking-tallies bar chart appears.
5. Confirm chart uses real API data.
6. Create an event and upload an image.
7. Replace that image.
8. Confirm the old image URL no longer serves the previous file where expected.
9. Attempt an oversized upload.
10. Confirm it is rejected.
11. Open an event with weather.
12. Confirm description renders.
13. Confirm icon renders or falls back cleanly.
14. Open Swagger.
15. Confirm POST /api/Users is absent.
16. Register through /api/Auth/register.
17. Confirm duplicate registration is rejected.
18. Confirm a public request cannot assign Admin role.

==================================================
FINAL REPORT
==================================================

At completion, report:

- Audit result for each mentor finding
- Root causes
- Files created
- Files modified
- Dependency added
- Chart implementation summary
- Upload size-limit strategy
- Old-image deletion behavior
- Weather contract correction
- Removed endpoint
- Security review document location
- Tests added
- Backend build result
- Backend test result
- Frontend build result
- Manual verification status
- Remaining risks

Important constraints:

- Inspect before editing.
- Do not rewrite unrelated architecture.
- Do not break Docker, authentication, event CRUD, or existing routes.
- Do not commit secrets or real API keys.
- Do not claim security controls that are not implemented.
- Do not keep POST /api/Users as a second registration mechanism.
- Do not use hardcoded chart data.
- Keep changes focused on the mentor feedback.