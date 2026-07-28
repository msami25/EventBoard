# Sprint Plan: Event Waitlist and Notifications

## Sprint frame and capacity

- **Length:** one working week
- **Team:** two developers
- **Gross capacity:** 10 developer-days
- **Planned capacity:** 8 developer-days after reserving 2 developer-days for
  planning, review, support, integration, and release contingency
- **Forecast:** 20 story points, based on an assumed team velocity of roughly
  18–22 points for a comparable week

Story points express relative uncertainty, complexity, and effort; they are not
hours. All estimates below are initial AI-assisted suggestions and require team
agreement during planning.

## Sprint goal

Let authenticated users safely join and manage an event waitlist when capacity
is full, promote the next eligible user reliably when space opens, and notify
users through an accessible in-app experience.

## Scope and assumptions

- Event capacity is a prerequisite field and RSVP remains the source of
  attendance state.
- The first release uses FIFO ordering with a deterministic tie-breaker.
- Notifications are in-app and persisted; email, SMS, and push delivery are not
  included.
- One user may have at most one active waitlist entry per event.
- Existing JWT claim-derived identity, DTO boundaries, EF Core migrations,
  Serilog/Seq observability, and React patterns are reused.
- Product will approve copy, promotion expiry behavior, and whether a promoted
  place is immediately confirmed before implementation is finalized.

## Prioritized user stories and acceptance criteria

| Priority | Story | Points | Short justification |
|---:|---|---:|---|
| 1 | **As an authenticated attendee, I want to join an event waitlist when the event is full so that I can be considered if space becomes available.** | 5 | New persisted state, capacity/concurrency rules, API/UI work, migration, and authorization tests. |
| 2 | **As a waitlisted attendee, I want to see my position and leave the waitlist so that I can manage my plans.** | 3 | Reuses story 1's model but needs ownership-safe queries, position semantics, and UI states. |
| 3 | **As a waitlisted attendee, I want to be promoted in order when a confirmed place opens so that allocation is fair and reliable.** | 5 | Transactional RSVP/waitlist coordination and race-condition coverage make this high risk. |
| 4 | **As an attendee, I want an in-app notification when my waitlist status changes so that I know when action is required.** | 5 | Adds persisted notifications, unread state, endpoints, UI, and integration with promotion. |
| 5 | **As an attendee, I want notification controls to be keyboard and screen-reader accessible so that I can understand and manage status changes without relying on visual cues.** | 2 | Focused UI semantics and tests, with limited new backend behavior. |
|  | **Selected total** | **20** | Fits the assumed 18–22 point one-week forecast, with scope guarded below. |

### Story 1 acceptance criteria

- When event capacity is reached, an authenticated non-attendee can join the
  waitlist and receives an entry identifier, status, joined timestamp, and
  current position through a DTO.
- A user already confirmed or actively waitlisted cannot create a duplicate
  entry; concurrent duplicate requests result in one entry and a stable
  conflict response.
- The API derives user identity from validated claims and rejects anonymous
  requests.
- Joining is rejected for cancelled/past events and when a place is currently
  available; validation responses use the established API error contract.
- Migration, unit, and integration tests cover success, authorization,
  duplicates, full/not-full boundaries, and concurrent attempts.

### Story 2 acceptance criteria

- The current user can list only their own active waitlist entries and positions.
- The current user can leave their own entry; leaving another user's entry is
  impossible through the contract and returns no sensitive existence details.
- Position is deterministic by joined time and stable unique tie-breaker.
- The event detail and dashboard show loading, empty, joined, position, error,
  and leave-confirmation states.

### Story 3 acceptance criteria

- Cancelling/removing a confirmed RSVP promotes exactly the earliest eligible
  active waitlist entry within one database transaction.
- Two concurrent vacancy operations cannot overbook capacity or promote the
  same entry twice.
- Cancelled/ineligible entries are skipped deterministically and the outcome is
  idempotent on retry.
- Promotion updates RSVP/waitlist state and creates the corresponding
  notification atomically.
- Tests cover FIFO order, no waitlist, multiple vacancies, retry, rollback, and
  concurrency behavior against a relational provider where practical.

### Story 4 acceptance criteria

- A promoted user receives one persisted in-app notification containing a safe
  event reference, status, created timestamp, and read state.
- An authenticated user can list only their notifications and mark one or all
  as read; another user's identifiers reveal no notification content.
- Duplicate processing does not create duplicate promotion notifications.
- The UI displays unread count and newest-first items and handles loading,
  empty, and failure states.
- Notification creation and delivery failures are logged with correlation
  fields and without secrets or message-body personal data.

### Story 5 acceptance criteria

- Notification controls are operable by keyboard with visible focus.
- Unread state and promotion status are conveyed through text/semantics, not
  color alone; dynamic updates use an appropriate live region without repeated
  announcements.
- Buttons have accessible names, focus order is logical, and automated
  accessibility checks report no new critical violations.

## Technical tasks and ownership

| Sequence | Task | Primary | Reviewer/support |
|---:|---|---|---|
| 1 | Confirm capacity, FIFO, promotion, expiry, and notification copy decisions; sketch DTO/API contracts | Developer A | Developer B, product |
| 2 | Add waitlist/notification models, constraints, indexes, EF configuration, and migration | Developer A | Developer B |
| 3 | Implement claim-derived waitlist commands/queries, position calculation, and validation | Developer A | Developer B |
| 4 | Add relational concurrency test fixture and promotion transaction/idempotency logic | Developer A | Developer B |
| 5 | Build event-detail/dashboard waitlist states and API client integration | Developer B | Developer A |
| 6 | Implement notification endpoints, unread/read behavior, and promotion integration | Developer A | Developer B |
| 7 | Build notification center/badge and accessible interactions | Developer B | Developer A |
| 8 | Add unit, integration, component, accessibility, and regression tests; update API/operations docs | Shared | Cross-review |
| 9 | Run migration rehearsal, full quality gates, exploratory accessibility pass, and release review | Shared | Product/QA |

## Dependencies and sequencing

Capacity and promotion semantics must be agreed before schema freeze. Story 1's
schema and constraints precede stories 2 and 3. Promotion rules precede the
story 4 integration, although Developer B can build UI states against agreed
DTO fixtures in parallel. Story 5 follows the notification interaction design.
The migration rehearsal, concurrency tests, and end-to-end promotion flow are
release gates.

## Cross-cutting requirements

- **Security/privacy:** derive ownership from JWT claims; authorize every
  waitlist/notification route; use DTOs; validate event/user state; avoid
  identifier enumeration; log no tokens, message bodies, or unnecessary
  personal data; document retention/deletion for notifications.
- **Reliability:** enforce database uniqueness and capacity invariants, use a
  transaction for vacancy/promotion/notification, make retries idempotent, pass
  cancellation tokens, and emit correlated structured outcome metrics.
- **Performance:** index active entries by event/order and notifications by
  user/read/created time; paginate notification history; avoid N+1 position and
  unread-count queries.
- **Accessibility:** meet WCAG 2.2 AA interaction expectations for keyboard,
  focus, labels, contrast, non-color state, and live updates; retain usable
  error and empty states.

## Risks and mitigations

| Risk | Mitigation |
|---|---|
| Concurrent cancellations overbook or double-promote | Database constraints, transactional locking/concurrency strategy, idempotency key/state, and relational concurrency tests. |
| Product ambiguity around promotion/expiry causes rework | Resolve and record rules on day 1; defer expiry automation if not agreed. |
| Position queries become expensive | Purpose-built indexes, server-side query, pagination, and representative query-plan/test data. |
| Notification and RSVP state diverge | Persist both in the same transaction; retry from durable state rather than fire-and-forget memory work. |
| Migration affects existing RSVP data | Additive migration, review generated SQL, backup/rollback plan, and staging rehearsal. |
| Two-developer integration bottleneck | Small vertical PRs, agreed contracts, daily integration, and mandatory cross-review. |
| Scope exceeds the one-week forecast | Preserve stories 1–3 first; keep email/SMS, admin management, and expiry automation out of scope. |

## Definition of Done

- Acceptance criteria pass and product confirms the end-to-end full-event,
  waitlist, vacancy, promotion, and notification flow.
- Backend unit/integration tests, frontend tests, accessibility checks, build,
  and lint pass; concurrency behavior is tested on a relational database.
- Migration is reviewed, applies to a representative database, and has rollback
  guidance.
- Authorization, ownership isolation, DTO exposure, logging privacy, query
  shape, and accessibility receive cross-review.
- API, user-facing, operational, and monitoring documentation is updated.
- No critical/high security or accessibility defect remains; observability
  supports promotion failures and duplicate/over-capacity detection.

## Out of scope

- Email, SMS, mobile push, digests, or third-party delivery providers
- Paid reservations, seat maps, or multiple ticket quantities
- Admin waitlist reordering/bulk management
- User-configurable channels or quiet hours
- Automated promotion expiry and multi-step reminder campaigns
- Historical analytics, recommendation engines, or cross-event waitlists

## Capacity check

The selected stories total **20 points**, within the assumed **18–22 point**
one-week forecast. The team has **8 planned developer-days**, not 10: two days
of gross capacity remain reserved for ceremonies, reviews, support, integration,
and release contingency. Parallel ownership separates backend/schema work from
frontend interaction work after the day-1 contract checkpoint. Stories 1–3 are
the critical path (13 points); stories 4–5 consume the remaining 7 points and
are bounded to persisted in-app notifications. The team must re-estimate and
agree the forecast before commitment; points must not be converted directly
into hours.
