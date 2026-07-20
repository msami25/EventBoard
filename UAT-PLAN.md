# User Acceptance Test Plan

## Purpose

This plan verifies EventBoard from the browser and API across anonymous, authenticated user, and administrator roles. It is designed to be repeatable and to double as the Loom recording script.

## Preconditions

1. Use a local evaluation environment, not production data.
2. Copy `.env.example` to `.env` and provide unique local values.
3. Start the stack with `docker compose up --build -d`.
4. Wait until `docker compose ps` reports `sqlserver`, `api`, and `frontend` healthy.
5. Open `http://localhost:8080`.
6. Use the local seed account identifiers in `backend/Data/DbInitializer.cs`, or register a disposable normal user. Do not show passwords, tokens, cookies, or `.env` contents in screenshots or the recording.
7. Prepare one valid JPG, PNG, GIF, or WebP image no larger than 5 MB using non-sensitive content.

## Evidence naming

If screenshots are required, save them outside Git or in an approved external evidence system using:

```text
UAT-<case>-<short-description>-YYYYMMDD.png
```

Blur browser extensions, notifications, tokens, email addresses not created for testing, and local filesystem details. Record the evidence link in the execution table; do not commit sensitive screenshots.

## Execution table

| Case | Role | Procedure | Expected result | Evidence |
|---|---|---|---|---|
| UAT-01 | Anonymous | Open `/`; search for a known event; open its detail page | Event list and detail render without login; no sensitive user fields appear | Screen + public API `200` |
| UAT-02 | Anonymous | Open `/dashboard` and `/admin` | Both routes redirect to `/login`; protected APIs return `401` | Screen + network/status |
| UAT-03 | Anonymous | Attempt login with an invalid password | Generic failure; API returns `401`; no token appears in response | Screen + status |
| UAT-04 | User | Register a disposable account or log in with a local user | Navigation shows Create Event, My Dashboard, and Logout; no Admin Panel | Screen |
| UAT-05 | User | Open an event and choose Yes, Maybe, then No as appropriate | Current choice and aggregate counts update; repeated changes do not create duplicate rows | Before/after screen |
| UAT-06 | User | Open `/dashboard` | Only the current user's organized events and RSVPs appear; empty states are usable | Screen |
| UAT-07 | User | Open `/events/create`; submit valid future details and an allowed image | Event returns `201`, appears publicly, belongs to the authenticated user, and image loads | Form, new event, image URL |
| UAT-08 | User | Submit missing/invalid data, unsafe image, and oversized image | Request is rejected with `400`, `413`, or `415` as appropriate; no partial event remains | Error screen/status |
| UAT-09 | User | Attempt `/admin` and an admin API | UI redirects to dashboard; API returns `403` | Screen + status |
| UAT-10 | Admin | Log in and open `/admin` | Statistics show user/event/RSVP totals and safe recent activity | Dashboard screen |
| UAT-11 | Admin | Open `/admin/users`; promote/demote and disable/re-enable a disposable user | Changes persist; disabled user cannot authenticate; history remains | Before/after screens |
| UAT-12 | Admin | Attempt to demote or disable the final enabled admin in an isolated dataset | Operation returns conflict and preserves one enabled admin | Error/status |
| UAT-13 | Admin | Open events, categories, and RSVPs administration | Lists render; authorized mutations succeed; confirmations protect destructive UI actions | Screens |
| UAT-14 | Admin | Upload a replacement valid event image | Image path changes and new image is accessible | Before/after image |
| UAT-15 | Any | Request a missing event and observe weather without a configured key | Missing event returns `404`; weather reports graceful unavailability | Screen/status |
| UAT-16 | Operator | Run `docker compose down`, then `docker compose up -d` | Created event and uploaded image remain; all services return healthy | Status + same record/image |
| UAT-17 | Operator | In a separate Compose project, start with new named volumes | Migrations apply and seed data appears exactly once | Logs + database counts |

## Current execution record

On 2026-07-20, the automated suite and operator checks covered UAT-01 through UAT-10, UAT-13, and UAT-15 through UAT-17. UAT-11 and UAT-12 mutation edge cases passed in `AdminUsersApiTests` and `AuthenticationEnforcementTests`; the Phase 8 browser run intentionally did not leave account mutations behind. UAT-14 remains a human recording step: secure image creation and persistence were verified, but an admin replacement upload was not recorded as manual evidence. See `EVIDENCE.md` for exact results.

## Persistence procedure

1. Record the created event ID, title, and image URL.
2. Confirm both return `200` before restart.
3. Run `docker compose down`. Do not use `-v`.
4. Run `docker compose up -d` and wait for health.
5. Confirm the same event and image.
6. Record that deleting named volumes destroys local data.

For a clean-start test, use a unique project name and alternate host port. Delete only that disposable project's volumes after verification.

## Loom recording plan

Target length: 6–8 minutes.

1. **Opening (20 seconds):** show repository root and state the architecture and validation date.
2. **Deployment (40 seconds):** show `docker compose ps` with three healthy services; do not show `.env`.
3. **Anonymous flow (45 seconds):** browse/search events and open event details.
4. **User flow (90 seconds):** log in, update an RSVP, show My Dashboard, and create an event with an image.
5. **Authorization (40 seconds):** show that a user cannot access the admin route; mention API `403` evidence.
6. **Admin flow (90 seconds):** show statistics, users, events, categories, and RSVP views.
7. **Persistence (45 seconds):** show the identifiable event and image after the documented restart; do not rerun a destructive volume operation during recording.
8. **Quality gates (40 seconds):** show the `EVIDENCE.md` command table and 88/88 test result.
9. **Limitations (30 seconds):** state weather-key, HTTP/TLS, Data Protection, in-memory blacklist, and human screenshot/recording boundaries.

### Narration checklist

- Say which role is active before each section.
- Explain that identity comes from JWT claims, not form ownership fields.
- Call out named database and upload volumes.
- Never display a password, JWT, refresh cookie, connection string, `.env`, or personal notification.
- Do not say “production ready”; say “validated local Docker deployment.”

### Recording completion checklist

- [ ] Three healthy services visible.
- [ ] Anonymous list/detail shown.
- [ ] User RSVP, dashboard, and event creation shown.
- [ ] Normal-user admin denial shown.
- [ ] Admin statistics and management views shown.
- [ ] Persistent event/image shown.
- [ ] Automated validation results shown.
- [ ] Known limitations stated.
- [ ] Link stored outside Git and added to the delivery record.
