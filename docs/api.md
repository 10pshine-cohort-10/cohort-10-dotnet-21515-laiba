# API Reference

## Base URL

`https://localhost:7132` (Development, `https` profile in `launchSettings.json`). Send passwords and tokens only over HTTPS. The HTTP endpoint `http://localhost:5063` is loopback-only for local development and does not encrypt traffic. If an existing frontend `.env` uses that HTTP URL, update `VITE_API_BASE_URL` to `https://localhost:7132`. The OpenAPI document is at `/openapi/v1.json` (Development only).

## Authentication

JWT bearer tokens. Call `POST /api/auth/login` and send the returned token on every other request:

```
Authorization: Bearer <accessToken>
```

- Tokens are signed with HS256 and validated for signature, issuer, audience and expiry (no clock skew). Lifetime is `Jwt:AccessTokenLifetimeMinutes` (default 60).
- Claims: `sub` (user id), `email`, `role` (`Admin` or `User`), `jti`.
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
| 404 | Resource not found |
| 409 | Email already registered |
| 429 | Too many login or registration attempts from this IP address; the `Retry-After` header says how many seconds to wait |
| 500 | Unexpected error - generic message only; details are logged, never returned (outside Development) |

## Endpoints

| Method | Route | Description | Auth required |
| ------ | ----- | ----------- | -------------- |
| POST | `/api/auth/register` | Register a new account (always role `User`) | Public |
| POST | `/api/auth/login` | Exchange email + password for an access token | Public |
| GET | `/api/users/me` | Current user's profile | Any authenticated user |
| GET | `/api/users?page=1&pageSize=20` | Paged list of users (id, name, email) | Admin |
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

### GET /api/users/me

`200` -> `{ "id", "name", "email", "role" }`. The user id comes from the token only. Errors: `401`, `404`.

### GET /api/users

Query: `page` (default 1, 1-21474836), `pageSize` (default 20, 1-100).

`200` -> `{ "items": [{ "id", "name", "email" }], "page", "pageSize", "totalCount", "totalPages" }`. Errors: `400`, `401`, `403`.
