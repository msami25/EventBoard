# EventBoard User Acceptance Test Plan

## Scope and execution rules

This plan covers the user-facing acceptance risks requested for EventBoard.
Execute against a disposable UAT environment. Never place real passwords,
tokens, cookies, or API keys in this document or its evidence files.

Allowed statuses are `Passed`, `Failed`, `Not Run`, and `PENDING`. All cases
below are currently `Not Run`; automated unit/integration results do not count
as manual UAT execution.

## Environment record

| Field | Value |
| --- | --- |
| Branch | `feature/testing-coverage-v2` |
| Application URL | PENDING |
| API/Swagger URL | PENDING |
| Database | PENDING |
| Docker version | PENDING |
| Browser/version | PENDING |
| Tester | PENDING |
| Execution date | PENDING |

## Acceptance cases

### UAT-AUTH-01 — Register a user

- Risk: High
- Preconditions: Application and database are running; email is not registered.
- Test data: `uat.new@example.test`; a unique strong test password kept outside evidence.
- Steps: Open Register; enter valid data; submit; inspect the resulting authenticated state and database record.
- Expected result: Registration succeeds; role is `User`; password is stored only as a BCrypt hash; refresh token is delivered only through the configured secure mechanism.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-auth-01.png`

### UAT-AUTH-02 — Reject duplicate registration

- Risk: High
- Preconditions: `uat.duplicate@example.test` is already registered.
- Test data: Same email with any valid test password.
- Steps: Submit registration again; inspect response and user count.
- Expected result: A safe duplicate-email error is shown; no second user or credentials are created.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-auth-02.png`

### UAT-AUTH-03 — Valid login

- Risk: High
- Preconditions: Enabled UAT user exists.
- Test data: Registered UAT email and its test password.
- Steps: Open Login; enter valid credentials; submit; access a protected user page.
- Expected result: Login succeeds and the protected page loads under the correct identity and role.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-auth-03.png`

### UAT-AUTH-04 — Wrong password

- Risk: High
- Preconditions: UAT user exists.
- Test data: Valid UAT email and an incorrect password.
- Steps: Submit login; inspect response and confirm protected pages remain inaccessible.
- Expected result: A generic invalid-credentials response appears; no authenticated session or tokens are issued.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-auth-04.png`

### UAT-AUTH-05 — Refresh token

- Risk: High
- Preconditions: User has a valid refresh cookie and an expired/expiring access token.
- Test data: Browser session created by a normal UAT login.
- Steps: Trigger `POST /api/Auth/refresh` through the application or Swagger with the cookie; retry a protected request.
- Expected result: A new access token and rotated refresh cookie are issued; the protected request succeeds.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-auth-05.png`

### UAT-AUTH-06 — Reject revoked refresh token

- Risk: Critical
- Preconditions: Preserve a test refresh-token value only in a secure test tool, then rotate or revoke it.
- Test data: Previously valid, now revoked test refresh token.
- Steps: Attempt refresh using the revoked token; inspect response and token records.
- Expected result: Refresh is rejected; no new token is issued; the revoked token stays revoked.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING sanitized API response; never capture the token.

### UAT-AUTH-07 — Logout

- Risk: High
- Preconditions: User is logged in.
- Test data: Current UAT session.
- Steps: Log out; retry a protected request; attempt refresh from the logged-out browser.
- Expected result: Logout succeeds, client credentials are cleared/revoked as implemented, and protected access is denied.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-auth-07.png`

### UAT-AUTHZ-01 — Unauthorized request

- Risk: High
- Preconditions: No authenticated browser/API session.
- Test data: A known protected endpoint.
- Steps: Call the endpoint without credentials.
- Expected result: API returns 401 and does not disclose protected data.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING sanitized response capture.

### UAT-AUTHZ-02 — Forbid non-admin request

- Risk: Critical
- Preconditions: Log in as a normal `User`.
- Test data: An admin-only endpoint or admin dashboard URL.
- Steps: Navigate/call the admin resource.
- Expected result: UI blocks/redirects the user and API returns 403; no admin data is exposed.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-authz-02.png`

### UAT-EVENT-01 — Browse events

- Risk: Medium
- Preconditions: At least one published event exists.
- Test data: Seeded UAT event.
- Steps: Open the public event list; open an event detail page.
- Expected result: Event title, description, date, location, and category display correctly without sensitive user fields.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-event-01.png`

### UAT-EVENT-02 — Create event

- Risk: High
- Preconditions: Authorized event creator/admin is logged in; category exists.
- Test data: Unique title, future date, valid category/location, valid test image if required.
- Steps: Open Create Event; complete required fields; submit; reopen created event.
- Expected result: Event is created once with the authenticated organizer and supplied values.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-event-02.png`

### UAT-RSVP-01 — RSVP to event

- Risk: High
- Preconditions: Normal user is logged in; event accepts RSVPs.
- Test data: One UAT event and response supported by the UI.
- Steps: Open event; submit RSVP; refresh; inspect dashboard/booking state.
- Expected result: RSVP persists once for the current user and displays the selected response.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-rsvp-01.png`

### UAT-DASH-01 — User dashboard

- Risk: Medium
- Preconditions: User has at least one created event or RSVP.
- Test data: UAT user activity from previous cases.
- Steps: Open user dashboard; inspect event and RSVP sections; follow a detail link.
- Expected result: Only the authenticated user's activity appears and navigation works.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-dash-01.png`

### UAT-DASH-02 — Admin dashboard

- Risk: High
- Preconditions: Admin is logged in; representative users/events/bookings exist.
- Test data: Seeded UAT administrative data.
- Steps: Open admin dashboard; inspect cards and analytics; compare visible counts with API/database values.
- Expected result: Dashboard is admin-only and displays accurate live statistics without console errors.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-dash-02.png`

### UAT-UPLOAD-01 — Valid image upload

- Risk: High
- Preconditions: Authorized upload route is available.
- Test data: Small valid PNG/JPEG with matching extension, MIME type, and signature.
- Steps: Upload image; save event; load returned image URL.
- Expected result: Upload succeeds under a generated filename and the image renders.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-upload-01.png`

### UAT-UPLOAD-02 — Invalid image upload

- Risk: Critical
- Preconditions: Authorized upload route is available.
- Test data: Disguised non-image, disallowed extension/MIME, and oversized file.
- Steps: Attempt each upload; inspect response, event state, and uploads directory.
- Expected result: Every invalid upload is rejected with no event-path change and no retained unsafe file.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING sanitized response captures.

### UAT-WEATHER-01 — Weather display and fallback

- Risk: Medium
- Preconditions: Weather integration is configured with a non-production UAT key; event has a valid location.
- Test data: One valid city and one unavailable/invalid location.
- Steps: Open both event pages; inspect temperature/description/icon and fallback behavior.
- Expected result: Valid weather renders without undefined values; unavailable weather shows a graceful message and no broken UI.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-weather-01.png`

### UAT-DEPLOY-01 — Docker startup

- Risk: Critical
- Preconditions: Docker is running; required non-secret configuration is prepared.
- Test data: Clean UAT compose project name and ports.
- Steps: Build images; start compose stack; inspect health/logs; open frontend and API.
- Expected result: All required services become healthy/reachable without secrets appearing in logs.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING sanitized `docker compose ps` capture.

### UAT-PERSIST-01 — Database persistence

- Risk: Critical
- Preconditions: Docker/application stack uses a persistent database volume.
- Test data: Uniquely named UAT event or RSVP.
- Steps: Create data; restart application containers; query/reopen the record.
- Expected result: The same record remains once with unchanged ownership and values.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING sanitized before/after capture.

### UAT-PERSIST-02 — Upload persistence

- Risk: High
- Preconditions: Deployment uses the intended upload volume/path.
- Test data: Unique valid image associated with a UAT event.
- Steps: Upload image; record URL; restart/recreate application container as deployment permits; request URL again.
- Expected result: Image remains available and associated with the same event after restart.
- Actual result: Not executed.
- Status: Not Run
- Evidence reference: PENDING `docs/evidence/uat-persist-02.png`

## Exit criteria

- No Critical or High case is Failed.
- All PENDING environment fields are completed.
- Evidence excludes secrets and personal data.
- Any failure has a linked defect, owner, retest date, and final disposition.
