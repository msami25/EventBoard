# Acceptance Matrix

Status reflects evidence available on 2026-07-20. “Verified” means a current automated or operator check passed; it does not replace the human Loom recording identified in `UAT-PLAN.md`.

| ID | Acceptance criterion | Automated evidence | Operator evidence | Status |
|---|---|---|---|---|
| AC-01 | Fresh startup applies migrations and seeds required data once | `DbInitializerTests`; Docker clean-start database query in `EVIDENCE.md` | Isolated Compose project produced 5 migrations, 5 categories, 4 users, and 10 events | Verified |
| AC-02 | Anonymous visitor can browse public event list and details without sensitive fields | `EventsApiTests`; `SecurityResponseTests` | `/` rendered events; public API `200`; missing event `404` | Verified |
| AC-03 | User can register, log in, and log out with protected token responses | `AuthControllerTests`; `SecurityResponseTests`; `AuthenticationEnforcementTests` | Admin and user login flows rendered; invalid login `401`; logout returned to login | Verified |
| AC-04 | Authenticated user can create and update one RSVP with accurate counts | `RsvpApiTests`; `RsvpServiceTests`; `AdminRsvpIdentityTests` | Alice changed Rock Fest from Maybe to Yes, counts updated, then original Maybe state was restored | Verified |
| AC-05 | Personal dashboard is isolated to the authenticated user's events and RSVPs | `UserDashboardApiTests` | Alice dashboard rendered My Events and My RSVPs; anonymous request `401` | Verified |
| AC-06 | Authenticated user can create a public event with a validated persistent image | `EventCreationApiTests`; `EventCreationServiceTests`; `FileStorageServiceTests` | Create Event form rendered; Phase 7 event/image survived container recreation | Verified |
| AC-07 | Admin can list users, change role/status, and cannot remove the final enabled admin | `AdminUsersApiTests`; `AuthenticationEnforcementTests` | Admin Users view rendered; admin API `200`; user API `403` | Verified |
| AC-08 | Admin statistics accurately summarize users, events, RSVPs, and recent activity | `AdminStatisticsApiTests` | Admin statistics dashboard rendered; API `200` | Verified |
| AC-09 | Admin can access event, category, RSVP, and user management views | Integration authorization tests and controller coverage | All four management routes rendered under the admin layout | Verified |
| AC-10 | Authorization and response contracts protect secrets and ownership | `SecurityResponseTests`; role-specific integration tests | Anonymous admin `401`; normal user admin `403`; browser role redirect passed | Verified |
| AC-11 | Docker deployment builds, routes traffic, and reports healthy dependencies | Required Compose config/build commands | API, frontend, and SQL Server healthy; browser bundle uses relative `/api` | Verified |
| AC-12 | Database and uploads persist across ordinary Compose recreation | Phase 7 runtime verification | Identifiable event and PNG remained after `down`/`up`; primary named volumes retained | Verified |
| AC-13 | A reviewer can repeat validation and demonstration without hidden steps | Build/test commands and this matrix | `README.md`, `UAT-PLAN.md`, `EVIDENCE.md`, ADRs, and Loom checklist | Verified; Loom capture pending |

## Evidence boundaries

- No screenshot or Loom file is committed or claimed.
- UI observations are textual operator evidence from the local Docker deployment.
- Admin mutation edge cases are primarily backed by automated integration tests; the manual run avoided leaving role/status changes behind.
- Weather behavior was observed in its documented graceful-unavailable state because no weather API key was configured.
