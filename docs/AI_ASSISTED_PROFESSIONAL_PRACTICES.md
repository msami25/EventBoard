# AI-Assisted Professional Practices

## Assistance used

AI helped organize:

- an ADR template covering context, alternatives, decision, consequences,
  privacy, operations, and superseding conditions;
- a one-week sprint-plan template with user stories, acceptance criteria,
  Fibonacci estimates, ownership, dependencies, risks, capacity, and Definition
  of Done;
- a severity-ordered peer-review structure and respectful, GitHub-ready comment
  drafts;
- repository and pull-request evidence checklists for configuration,
  authorization, EF queries, benchmarks, health probes, and documentation.

## Human customization and corrected assumptions

The artifacts were customized to EventBoard's actual source rather than a
generic architecture:

- Serilog was confirmed as the active ASP.NET Core provider with Console and
  Seq sinks; Seq was confirmed as a Compose service with persistent storage and
  repository-specific runbook queries.
- The ADR separates Serilog's event creation/routing role from Seq's
  storage/query/dashboard role and records that Seq is not an API startup
  dependency.
- The sprint uses the repository's claim-derived identity, EF migration, DTO,
  React, and operational patterns. Capacity was reduced from ten gross to eight
  planned developer-days to account for non-feature work.
- An initial assumption that an unchanged array response made pagination
  compatible was corrected after checking the real frontend: it makes one
  unpaged request and ignores pagination headers.
- The PR's “projection” label was corrected after the query was confirmed to
  use `Include` and controller-side mapping.
- The JWT fail-fast claim was checked against Compose and appsettings; the
  committed Production fallback satisfies the new length check.
- The rate-limit claim was checked against the Nginx proxy and absence of
  forwarded-header processing.

## Estimates requiring team validation

The 20-point sprint forecast, each Fibonacci estimate, the assumed 18–22 point
velocity range, story split, and ownership are planning inputs—not commitments.
The two developers and product owner must agree capacity, promotion semantics,
concurrency strategy, accessibility scope, and Definition of Done. Story points
must not be converted directly into hours.

## Review evidence and limitations

Findings were confirmed against PR #1's real metadata, all changed filenames,
per-file patches, and head commit
`6e3cdb2d20a722fceecec69983c97cca4bb74a4e`. Supporting unchanged frontend,
Nginx, service, and configuration files were inspected where necessary to
validate compatibility and runtime impact. No finding was based only on the PR
description.

AI assistance can miss cross-file behavior, deployment-specific proxy/security
settings, generated SQL characteristics, race conditions, or product intent.
The peer branch was not checked out, and remote tests, Docker behavior,
benchmarks, and reported timing/test counts were not independently reproduced.
The saved review comments therefore require human approval and, after fixes,
runtime/CI verification. AI did not post comments, commit, or push.
