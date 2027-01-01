# Decisions Log

## ADR-001: Technology stack

**Status**: Accepted

**Context**: Need a stack for a college/internship task management assignment that is reviewed by CodeRabbit and a human supervisor, so conventional, well-documented technology choices matter more than novelty.

**Decision**: ASP.NET Core Web API + Entity Framework Core + SQL Server on the backend, React (Vite + TypeScript) on the frontend, Serilog for logging, xUnit for backend tests, SonarQube for static analysis and coverage.

**Reasons**:
- ASP.NET Core + EF Core + SQL Server is the standard, well-documented .NET combination for a relational CRUD app and matches the assignment's .NET focus.
- React + Vite + TypeScript gives a fast dev loop and type safety on the frontend with a mainstream, widely-supported toolchain.
- Serilog gives structured logging that's easy to query and extend with sinks later.
- xUnit is the de facto standard test framework for .NET and integrates cleanly with coverlet/SonarQube.
- SonarQube gives both the student and the supervisor an objective code-quality signal expected in professional workflows.

## ADR-002: Layered backend architecture

**Status**: Accepted

**Decision**: Four backend projects - Domain, Application, Infrastructure, Api - with dependencies flowing inward (Api/Infrastructure -> Application -> Domain).

**Reasons**: Keeps business rules (Domain/Application) independent of persistence and transport details, so EF Core or the Web API framework can change without touching business logic, and makes unit testing the core logic straightforward.

## ADR-003: Frontend pinned to TypeScript 5.9.3, not the scaffolded 7.0.2

**Status**: Accepted

**Context**: `npm create vite@latest -- --template react-ts` scaffolded TypeScript `~7.0.2` by default. Installing the approved ESLint toolchain (`typescript-eslint`) against it failed with an `ERESOLVE` dependency conflict.

**Decision**: Pin `typescript` to `5.9.3` (latest stable 5.x) in `frontend/package.json` instead of the scaffolded 7.x.

**Reasons**: `typescript-eslint@8.73.0` (the latest available) declares a peer dependency of `typescript >=4.8.4 <6.1.0` - it does not yet support the TypeScript 7 line. 5.9.3 is the latest version that satisfies that range and is fully supported by the rest of the approved frontend tooling (ESLint, Vitest, Testing Library). Revisit this pin once `typescript-eslint` adds TypeScript 7 support.

## ADR-004: Authentication with ASP.NET Core Identity and JWT

**Status**: Accepted

**Decision**:
- `ApplicationUser : IdentityUser<Guid>` lives in **Infrastructure**, not Domain. Application talks to it only through `IIdentityService`, so Domain/Application stay free of Identity/EF types.
- Identity is registered with `AddIdentityCore` (not `AddIdentity`) so no cookie scheme is added - unauthenticated API calls get `401` instead of a login redirect.
- Stateless JWT bearer access tokens (HS256, default 60 minutes), no refresh tokens. The signing key comes from user-secrets; startup fails if it is missing or shorter than 32 characters.
- A fallback authorization policy requires an authenticated user everywhere; only register, login, `/health` and the Development-only OpenAPI document are `[AllowAnonymous]`. Admin endpoints use the `AdminOnly` policy.
- Public registration always assigns the `User` role; `RegisterRequest` has no role field. The Admin account is seeded from user-secrets using create-only behavior: an existing account is never overwritten or auto-promoted, and changing `AdminSeed:Password` does not reset an existing Admin account.
- Login is rate limited per client IP address with ASP.NET Core's built-in limiter (default 10 attempts per 60 seconds, configurable under `LoginRateLimit`); excess attempts get `429`. IPv6 addresses within the same /64 share one allowance, so exhausting it can cause other addresses in that network to receive `429`.
- Registration has its own, separate limit per client IP address (default 10 attempts per 10 minutes, configurable under `RegisterRateLimit`). IPv6 addresses within the same /64 share one allowance, so exhausting it can cause other addresses in that network to receive `429`.
- Forgot password, reset password, email change confirmation, password change and email change requests share a third, separate limit per client IP address (default 10 attempts per 15 minutes, configurable under `AccountSecurityRateLimit:PermitLimit` and `AccountSecurityRateLimit:WindowSeconds`). Like the other limits it is validated at startup, so a missing or invalid value stops the API from starting.
- Access tokens carry a session stamp (`sst`) derived from the account's security stamp, and every request checks it against the database, so a role change, password change, password reset or email change ends earlier sessions at once. **Operational limitation**: API versions without this check accept any correctly signed, unexpired token. While such a version is serving traffic (a rolling deployment or a rollback), a revoked token keeps working there until it expires (at most `Jwt:AccessTokenLifetimeMinutes`). Do not run old and new versions side by side; if a rollback is needed, also rotate `Jwt:SigningKey` so tokens issued before the rollback stop working everywhere. Tokens issued by an older version have no session stamp and are rejected by this one, so users sign in again after the upgrade.
- Account lockout is intentionally not enabled: it would let anyone lock the Admin out by sending wrong passwords. The trade-off is that guesses spread over many IP addresses are not stopped.
- A login with an unknown email verifies the password against a dummy hash, so the response time does not reveal whether the email is registered.
- The limiter uses the connection's address and ignores `X-Forwarded-For`, which clients can forge. Behind a reverse proxy all clients would share one limit, so such a deployment must configure forwarded headers with the proxy as the only trusted source. Counters are kept in memory, per instance.
- Email addresses are not verified in this phase, so an account does not prove that its owner controls the address, and whoever registers an address first keeps it.
- **Accepted risk**: registration answers `409` for an email that is already registered, so it can be used to find out who has an account. The registration limit slows this down but does not prevent it. Giving the same answer in both cases only works if ownership is proven by email, and email verification is outside the scope of this phase.

**Reasons**: Identity provides a vetted password hasher (PBKDF2) and user store; JWT keeps the API stateless for the React client; the fallback policy makes "authenticated by default" the safe default so a new endpoint can't be left public by accident.

## ADR-005: .NET 10.0.16 servicing update and Serilog.AspNetCore 10.0.0

**Status**: Accepted

**Context**: NuGet audit reported DoS advisories (GHSA-47j5-f64q-w7xc, GHSA-fq9x-gv3c-8fxr, GHSA-jhxf-6qff-p2jg, GHSA-mr7c-36pq-2g89) in the 10.0.15 Microsoft packages, the transitive `Microsoft.Bcl.Cryptography` 10.0.2, and `System.Text.Json` 11.0.0 pulled in by `Serilog.AspNetCore` 11.0.0. With `TreatWarningsAsErrors` these break restore.

**Decision**: Move all Microsoft packages to 10.0.16, pin `Microsoft.Bcl.Cryptography` 10.0.16 in Infrastructure, and use `Serilog.AspNetCore` 10.0.0 (matches net10, avoids the 11.x `Microsoft.Extensions` packages).

## ADR-006: Task ownership and visibility

**Status**: Accepted

**Decision**:
- Admins create, edit, reassign, unassign and delete tasks; the assigned User can only view their tasks and change the status.
- Visibility is enforced in two layers: `TaskService` passes a scope (`RequestingUser.TaskScope` - the caller's id for a User, `null` for an Admin) to `TaskRepository`, which applies it inside every task query (`WHERE AssignedToUserId = @userId`). Controllers only translate the validated token into a `RequestingUser`. Admin-only service methods also check the role themselves (`ForbiddenException` -> 403) in addition to the `AdminOnly` policy.
- A User requesting a task that is not assigned to them gets `404`, not `403`, so the API does not reveal which task ids exist.
- Only users in the `User` role (and not `Admin`) can be assigned. The assignee's roles are only re-checked when the assignee changes.
- The past-due-date rule lives in `TaskService` (not the validator) because on update it depends on the stored due date: an overdue task stays editable while its date is unchanged.
- Enums are stored and serialized by name. Enum values start at 1 so a missing value (0) fails validation instead of silently defaulting.
- Categories are seeded reference data with fixed ids; no category management API in this phase.
- No optimistic concurrency: last save wins.
