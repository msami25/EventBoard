# ADR-002: JWT authentication and claim-derived identity

- Status: Accepted
- Date: 2026-07-20

## Context

The application has anonymous, user, and administrator capabilities. Ownership and authorization must not trust client-supplied user IDs. Account disablement and role changes must invalidate previously issued authentication.

## Decision

Use JWT bearer access tokens with issuer, audience, lifetime, signature, role, subject, and authentication-version validation. Derive the current user from the validated subject claim. Store rotating refresh tokens in SQL Server and deliver them through HttpOnly, Secure, SameSite=Strict cookies.

On each authenticated API request, load the current user and reject disabled, missing, role-mismatched, or stale authentication-version identities. Incrementing the authentication version and revoking refresh tokens invalidates authentication after role or status changes. Protect administrative controllers with the `Admin` role.

## Consequences

- Client ownership fields cannot select another user for RSVP, dashboard, or event creation operations.
- Role and status changes take effect for active tokens.
- Access-token blacklist state is process-local and is lost on API restart.
- Secure refresh cookies require an HTTPS-capable deployment for non-local production use.
- Signing keys must come from deployment secrets rather than committed production configuration.
