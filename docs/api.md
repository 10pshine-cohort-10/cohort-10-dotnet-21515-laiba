# API Reference

## Base URL

`https://localhost:7132` (Development, `https` profile in `launchSettings.json`). Send passwords and tokens only over HTTPS. The HTTP endpoint `http://localhost:5063` is loopback-only for local development and does not encrypt traffic. If an existing frontend `.env` uses that HTTP URL, update `VITE_API_BASE_URL` to `https://localhost:7132`. The OpenAPI document is at `/openapi/v1.json` (Development only).

## Cross-origin requests (CORS)

A browser front-end served from another origin may call the API only if its exact origin is listed in `Cors:AllowedOrigins`. Development allows `http://localhost:5173` (the Vite dev server, `appsettings.Development.json`); the base `appsettings.json` allows none. Each entry must be `scheme://host[:port]` with no user name or password, path, trailing slash or wildcard, or the API refuses to start. Allowed: `GET`, `POST`, `PUT`, `PATCH`, `DELETE`, the `Authorization` and `Content-Type` request headers, and reading the `Retry-After` response header. Credentials (cookies) are not allowed; send the bearer token in the `Authorization` header.

## Authentication

JWT bearer tokens. Call `POST /api/auth/login` and send the returned token on every other request:

```
Authorization: Bearer <accessToken>
```

- Tokens are signed with HS256 and validated for signature, issuer, audience and expiry (no clock skew). Lifetime is `Jwt:AccessTokenLifetimeMinutes` (default 60).
- Claims: `sub` (user id), `email`, `role` (`Admin` or `User`), `jti`, `sst` (session stamp: a hash of the account's Identity security stamp).
- Every request also checks that the account still exists and that `sst` is still current. A role change, password change, password reset or email change renews the security stamp, which ends every session issued before it (`401`), so a new role applies from the next sign-in and a demoted Admin loses Admin access at once.
- Every endpoint requires a valid token unless listed as public below (fallback authorization policy).
- Missing/invalid/expired token -> `401`. Valid token without the required role -> `403`.

## Errors

Errors have an RFC 7807 ProblemDetails body with a `traceId`. Unexpected errors (`500`) are logged with the same `traceId`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "An account with this email already exists.",
  "traceId": "0HN..."
}
```

Errors raised by the application use ProblemDetails, whatever the `Accept` header says. Per-field `errors` are included only in validation error responses (`400`). Other ProblemDetails responses, such as a duplicate-registration `409`, do not necessarily include an `errors` member. The content type is normally `application/problem+json`, with two exceptions:

- Requests rejected before they reach the application code - malformed JSON, a parameter of the wrong type (`?page=abc`) or an unsupported request media type (`415`) - return the same body labelled `application/json`.
- Requests that match no API endpoint, such as an unknown route, return a short plain-text message without a `traceId` if the `Accept` header allows neither JSON type (e.g. `Accept: text/html`).

| Status | When |
| --- | --- |
| 400 | Validation failed (`errors` lists messages per field) |
| 401 | Missing/invalid token, or invalid login credentials (always `"Invalid email or password."`) |
| 403 | Authenticated but not allowed (e.g. a User calling an Admin endpoint) |
| 404 | Resource not found - also returned when a User asks for a task that is not assigned to them |
| 409 | Email already registered, or a task was reassigned or deleted by another request while it was being changed |
| 429 | Too many login or registration attempts from this IP address; the `Retry-After` header says how many seconds to wait |
| 500 | Unexpected error - generic message only; details are logged, never returned (outside Development) |
| 503 | An email change confirmation could not be sent (email is turned off or the queue is full); nothing changed |

## Endpoints

| Method | Route | Description | Auth required |
| ------ | ----- | ----------- | -------------- |
| POST | `/api/auth/register` | Register a new account (always role `User`) | Public |
| POST | `/api/auth/login` | Exchange email + password for an access token | Public |
| GET | `/api/users/me` | Current user's profile | Any authenticated user |
| POST | `/api/auth/forgot-password` | Email a password reset link (same `202` whether or not the email is registered) | Public |
| POST | `/api/auth/reset-password` | Set a new password with the emailed link's values | Public |
| POST | `/api/auth/confirm-email-change` | Change the sign-in email with the emailed link's values | Public |
| GET | `/api/users?page=1&pageSize=20&role=User&search=jane` | Paged list of users (id, name, email, role, avatarUrl), optionally of one role or matching a search | Admin |
| PUT | `/api/users/{id}/role` | Make a user an Admin or a User | Admin |
| GET | `/api/profile` | The signed-in user's own profile | Any authenticated user |
| PUT | `/api/profile` | Update own name, bio and contact number | Any authenticated user |
| PUT | `/api/profile/avatar` | Upload or replace own profile picture (multipart) | Any authenticated user |
| DELETE | `/api/profile/avatar` | Remove own profile picture | Any authenticated user |
| POST | `/api/profile/password` | Change own password; returns a new token | Any authenticated user |
| POST | `/api/profile/email` | Request a sign-in email change (confirmation link sent to the new address) | Any authenticated user |
| GET | `/api/avatars/{fileName}` | A stored profile picture | Public |
| GET | `/api/tasks` | Paged, filterable task list - Admin: all tasks; User: only tasks assigned to them | Any authenticated user |
| GET | `/api/tasks/{id}` | Task detail (User: own assigned tasks only, otherwise 404) | Any authenticated user |
| POST | `/api/tasks` | Create a task, optionally assigned | Admin |
| PUT | `/api/tasks/{id}` | Replace a task's details and assignee (assign, reassign or unassign) | Admin |
| PATCH | `/api/tasks/{id}/status` | Change a task's status | Admin, or the task's assignee |
| DELETE | `/api/tasks/{id}` | Permanently delete a task | Admin |
| GET | `/api/categories` | Task categories (Work, Personal, Study, Other) | Any authenticated user |
| GET | `/health` | Health check | Public |
| GET | `/openapi/v1.json` | OpenAPI document (Development only) | Public |

### POST /api/auth/register

Request: `{ "name": "Jane", "email": "jane@example.com", "password": "Str0ng!Pass" }`. Any `role` field is ignored.

`201` -> `{ "id": "...", "name": "Jane", "email": "jane@example.com", "role": "User" }`. Errors: `400`, `409`, `429`.

Each client IP address gets `RegisterRateLimit:PermitLimit` attempts (default 10, failed ones included) per `RegisterRateLimit:WindowSeconds` (default 600). IPv6 addresses within the same `/64` share one allowance, so exhausting it can cause other addresses in that network to receive `429`. This limit is separate from the login limit.

The `409` reveals that an email is registered. This is an accepted risk, see ADR-004 in [decisions.md](decisions.md).

### POST /api/auth/login

Request: `{ "email": "jane@example.com", "password": "Str0ng!Pass" }`.

`200` -> `{ "accessToken": "...", "tokenType": "Bearer", "expiresAtUtc": "..." }`. Errors: `400`, `401`, `429`.

Each client IP address gets `LoginRateLimit:PermitLimit` attempts (default 10, successful ones included) per `LoginRateLimit:WindowSeconds` (default 60). IPv6 addresses within the same `/64` share one allowance, so exhausting it can cause other addresses in that network to receive `429`.

### Account recovery and email confirmation

`POST /api/auth/forgot-password` with `{ "email" }` -> `202` with no body, whether or not the email is registered. If it is and email is turned on, a reset link is queued for email. Errors: `400` (malformed email), `429`.

`POST /api/auth/reset-password` with `{ "userId", "token", "newPassword" }` -> `204`. The link's token comes from ASP.NET Core Identity: it expires after `AccountEmails:TokenLifetimeMinutes` (default 30), works once (the reset renews the security stamp it is bound to) and signs the account out everywhere. Errors: `400` with `errors.Token` for an unknown, used or expired link, `errors.NewPassword` for a password the policy rejects (the link still works), `429`.

`POST /api/auth/confirm-email-change` with `{ "userId", "newEmail", "token" }` -> `204`. The token is bound to that exact new email. The email (also the user name) changes and every session ends. Errors: `400` (`errors.Token`), `409` (the email was taken meanwhile), `429`.

The emails link to `AccountEmails:FrontendBaseUrl` + `/reset-password` or `/confirm-email`, never to the request's `Host` header, with the values in the URL fragment (`#userId=...&token=...`). Browsers never send a fragment to a server or in a `Referer` header. Tokens and passwords are never logged or returned by the API.

These endpoints, `POST /api/profile/password` and `POST /api/profile/email` share one budget per client IP address: `AccountSecurityRateLimit:PermitLimit` (default 10) per `AccountSecurityRateLimit:WindowSeconds` (default 900).

### Email delivery (SMTP)

Emails are sent in the background from a bounded in-memory queue, so a request never waits for the mail server and its response never reveals whether an email was delivered. If the queue is full, the email is dropped and logged: `forgot-password` still answers `202`, so the response does not reveal whether the account exists, while `POST /api/profile/email` answers `503` so the signed-in user knows to try again. A failed send is logged with its subject, the exception type and the SMTP status code only (never the exception message, which can quote the recipient, nor the recipient or the link) and dropped; queued emails are lost if the API stops. Settings, all under `Smtp`: `Host`, `Port` (default 587), `EnableSsl` (default `true`, STARTTLS; may be `false` only for a mail catcher on `localhost`), `SenderEmail`, `SenderName`, `Username`, `Password`. Keep them in user-secrets or environment variables, never in appsettings files. While `Smtp:Host` is empty, no email is sent and each attempt is logged as an error. The API checks these settings at startup: once `Smtp:Host` is set, `AccountEmails:FrontendBaseUrl` must be an absolute `http` or `https` URL; while it is empty, `FrontendBaseUrl` may be empty too, so a deployment without email still starts. With email turned off, no account email is written or queued: `forgot-password` still answers `202` and `POST /api/profile/email` answers `503`.

### GET /api/users/me

`200` -> `{ "id", "name", "email", "role", "avatarUrl" }`. The user id comes from the token only. Errors: `401`, `404`.

### GET /api/users

Query: `page` (default 1, 1-21474836), `pageSize` (default 20, 1-100), optional `role` (`Admin` or `User`, exact case), optional `search` (max 100 characters; matches names or emails containing it, ignoring case). `role=User` lists exactly the accounts a task can be assigned to; a user is `Admin` if they have the Admin role, otherwise `User`.

`200` -> `{ "items": [{ "id", "name", "email", "role", "avatarUrl" }], "page", "pageSize", "totalCount", "totalPages" }`. Errors: `400` (including an unknown `role`), `401`, `403`.

### PUT /api/users/{id}/role (Admin)

Request: `{ "role": "Admin" }` or `{ "role": "User" }`. `200` -> the user as in the list. The user's existing sessions end; the new role applies when they sign in again. Setting the role the user already has changes nothing. Every change and every refused change is logged for audit, with the acting Admin's id.

Errors: `400` (unknown role), `401`, `403` (not an Admin), `404` (unknown user), `409` when the change would leave no Admin (including an Admin demoting themselves as the last one), or when another role change ran at the same moment. Every change of Admin membership renews the Admin role's concurrency stamp, so of two overlapping changes the second fails instead of both passing the last-Admin check.

### Profile (/api/profile)

Every profile endpoint acts on the user in the token only, and none of them can change a role.

- `GET` -> `{ "id", "name", "email", "role", "bio", "phoneNumber", "avatarUrl", "createdAtUtc" }`. `createdAtUtc` is `null` for accounts created before it was recorded.
- `PUT` with `{ "name", "bio", "phoneNumber" }` -> `200` with the profile. `name` is required (max 100), `bio` max 500, `phoneNumber` optional (7-32 digits, spaces, dashes, dots or brackets, optional leading `+`). Other fields (such as `role` or `email`) are ignored. Errors: `400`, `401`.
- `PUT /avatar`, `multipart/form-data` with the field `file` -> `200` with the profile. Accepted: PNG, JPEG or WebP, at most 2 MB, 64-4096 pixels per side. The file's bytes are inspected; the declared content type must match them. The file is stored under a random server-generated name (never the uploaded name), outside the database, through the `IFileStorage` abstraction (local folder `FileStorage:RootPath`, default `App_Data/avatars` under the API's content root). Errors: `400` (`errors.File`), `401`.
- `DELETE /avatar` -> `200` with the profile.
- `POST /password` with `{ "currentPassword", "newPassword" }` -> `200` with a new `{ accessToken, tokenType, expiresAtUtc }`; every other session ends. Errors: `400` (`errors.CurrentPassword` or `errors.NewPassword`), `401`, `429`.
- `POST /email` with `{ "newEmail", "currentPassword" }` -> `202`. A confirmation link goes to the new address; the sign-in email changes only when it is confirmed. Errors: `400`, `401`, `409` (email in use), `429`, `503` (the confirmation could not be sent because email is turned off or the queue is full; nothing changed).

### GET /api/avatars/{fileName}

Public, because an `img` element cannot send a token. Names are random 128-bit values that only signed-in users ever see. `200` with the image (`Cache-Control: private, no-cache`, an `ETag`, `X-Content-Type-Options: nosniff`, a restrictive `Content-Security-Policy`), `304` when `If-None-Match` matches the ETag, or `404`. Shared caches may not keep a copy and browsers must revalidate before each use, so a replaced or removed picture stops being served as soon as its file is gone.

## Tasks

Enums are sent and received **by name**: `status` is `Pending` | `InProgress` | `Completed`; `priority` is `Low` | `Medium` | `High`. Dates are `YYYY-MM-DD`.

### Task object

```json
{
  "id": "…", "title": "Write report", "description": "Quarterly numbers",
  "status": "Pending", "priority": "High", "dueDate": "2026-12-20",
  "categoryId": "…", "categoryName": "Work",
  "assignedToUserId": "…", "assignedToName": "Jane",
  "createdByUserId": "…", "createdAtUtc": "2026-12-01T09:30:00Z", "updatedAtUtc": "2026-12-02T14:05:12.345Z"
}
```

`createdAtUtc` and `updatedAtUtc` are UTC ISO 8601 date-times that always end in `Z`; convert them to local time for display. `dueDate` is a date only (`yyyy-MM-dd`) with no time zone.

### Rules

- **Visibility**: an Admin sees every task. A User only ever sees tasks assigned to them; this is enforced in the service and in the database query itself, and any other task id returns `404` (the API does not reveal that it exists).
- **Who can change what**: only an Admin can create, edit, reassign, unassign or delete. The assignee (or an Admin) can change the status. A User calling an Admin-only action gets `403`, even for their own task.
- **Assignee**: optional. When set, it must be an existing user with the `User` role - Admin accounts cannot be assigned (`400`).
- **Category**: required; must be one of the seeded categories (`400` otherwise).
- **Status**: new tasks start as `Pending`; any status can change to any other (a `Completed` task can be reopened).
- **Due date**: optional. It cannot be in the past (UTC date) when creating a task or when an update changes it; an overdue task can still be edited if its due date is left unchanged.
- **Concurrency**: none - the last save wins.

### POST /api/tasks (Admin) · PUT /api/tasks/{id} (Admin)

Request (same body for both; `assignedToUserId: null` leaves/makes the task unassigned):

```json
{ "title": "Write report", "description": "Quarterly numbers", "priority": "High",
  "dueDate": "2026-12-20", "categoryId": "…", "assignedToUserId": "…" }
```

- `title`: required, max 200. `description`: optional, max 2000.
- POST -> `201` with the task and a `Location` header; PUT -> `200` with the task.
- Errors: `400` (validation, unknown category, invalid assignee, past due date), `401`, `403`, `404` (PUT, unknown task), `409` (PUT, another request changed the task's assignee or deleted it after it was read; nothing is saved, so a requested assignee or unassignment is never reported as saved while another one is kept).

### PATCH /api/tasks/{id}/status (Admin or assignee)

Request: `{ "status": "InProgress" }` -> `200` with the task. Errors: `400`, `401`, `404` (unknown task, or not assigned to the calling User), `409` (Admin only: another request reassigned or deleted the task after it was read).

The change is saved only if the task still has the assignee it was read with, checked in the database as part of the same update. A User whose task is reassigned or unassigned before their change is saved gets `404` and nothing changes. The returned task is read within the caller's visibility, so a User never receives a task that was reassigned away from them, even right after their change was saved (they get `404` instead).

### GET /api/tasks

Query: `page` (default 1, 1-21474836), `pageSize` (default 20, 1-100), optional `status`, `priority`, `categoryId`, and `search` (up to 200 characters: the title must contain it, ignoring case and surrounding spaces; blank means no title filter). All filters combine with each other, with paging and with the caller's visibility (a User only searches their own tasks).
Sorted by due date ascending (tasks without a due date last), then newest first.

`200` -> `{ "items": [ task, … ], "page", "pageSize", "totalCount", "totalPages" }`. Errors: `400`, `401`.

### DELETE /api/tasks/{id} (Admin)

`204` on success. Hard delete. Errors: `401`, `403`, `404`, `409` (another request reassigned or deleted the task after it was read).

### GET /api/categories

`200` -> `[{ "id": "…", "name": "Other" }, …]` sorted by name. A small fixed reference list, so it is not paginated.
