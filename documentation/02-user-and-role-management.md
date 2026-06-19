# Module 02 — User & Role Management

## Overview

Controls access to the system so multiple employees can use it securely. This module owns
identity, authentication, roles, and the activity log. Every other module depends on it for
sign-in and permission checks. It is built first (alongside Business Management).

## Roles

- **Owner** — unrestricted access to their business; the only role that can transfer ownership.
- **Administrator** — full operational + configuration access; manages users below them.
- **Manager** — runs operations (catalog, inventory, sales, reports) but not system config.
- **Cashier** — point-of-sale and customer lookup; cannot edit catalog or settings.
- **StockClerk** — inventory and stock movements; read-only on catalog and sales.

Authorization is enforced server-side with named policies: `Management` (Owner/Administrator/
Manager), `Sales` (the above plus Cashier), and role-specific policies. The deny-by-default
fallback requires an authenticated user on every endpoint.

## Features

### Authentication

**What & why.** Email + password sign-in issues a short-lived JWT access token and a rotating
opaque refresh token (only the SHA-256 hash is stored). New accounts are created Pending and
activated via a single-use emailed token; passwords can be reset the same way. Deactivated
accounts fail authentication immediately, even with an unexpired access token.

**Frontend.** Sign-in, forgot-password, reset-password, and activate-account screens render
outside the authenticated shell. The session is held in a signal store and persisted to
localStorage; an HTTP interceptor attaches the bearer token and performs a single silent refresh
on 401 before redirecting to sign-in.

**Backend.** `POST /api/auth/sign-in`, `/refresh`, `/sign-out`, `/forgot-password`,
`/reset-password`, `/activate`, `/change-password`. Anonymous auth endpoints are rate-limited per
IP. Account lockout after repeated failures.

### User creation, role assignment, permissions

**What & why.** Owners and Administrators create staff accounts, assign one of the five roles, and
deactivate accounts when staff leave. Role determines what each user can see and do.

**Frontend.** A Users screen (Owner/Administrator) listing accounts with role and status; create
invites a user (sends an activation email); edit changes role or deactivates.

**Backend.** `GET /api/users`, `POST /api/users` (creates Pending + sends activation), role/status
update endpoints, all under the `Management` policy.

### User activity logging

**What & why.** Security-relevant actions (sign-in, role changes, sensitive edits) are recorded in
an append-only audit log for accountability.

**Backend.** Slices that perform auditable actions write an `AuditLogEntry`. A read endpoint
exposes the log to Owner/Administrator.

## Data model

- **UserAccount**: Id, Email, Username, PasswordHash (null while Pending), Role, Status,
  FailedSignInCount, LockoutEndUtc, CreatedAtUtc.
- **RefreshToken / PasswordResetToken / ActivationToken**: hash, created/expires/used timestamps.
- **AuditLogEntry**: actor, action, target, timestamp, details.

## Integrations

Transactional email service for activation and password-reset emails.
