# cohort-10-dotnet-21515-laiba
Cohort 10 — .NET Fullstack (.NET+ReactJS) assignment for Laiba kanwal

## Overview

A web-based task management tool: register/login with roles (Admin, User), create/assign tasks with priority/category/due dates, and track progress on a dashboard. The backend currently implements **authentication, authorization, error handling and task management** (register/login with JWT, Admin/User roles, ProblemDetails errors, and tasks with assignment, status tracking and categories). See [docs/decisions.md](docs/decisions.md) for why this stack was chosen.

## Tech Stack

- **Backend**: ASP.NET Core Web API (.NET 10), Entity Framework Core, SQL Server, Serilog, FluentValidation, xUnit + Moq + FluentAssertions
- **Frontend**: React + Vite + TypeScript (strict), Tailwind CSS, TanStack Query, axios, react-hook-form + zod, react-router-dom, recharts
- **Quality**: SonarQube (static analysis + coverage), CodeRabbit (automated PR review)
- **Infra**: Docker Compose (SQL Server), Git

## Project Structure

This is the target structure for the project; `backend/` and `frontend/` land in their own follow-up PRs and are not part of this revision yet (see [Roadmap](#roadmap)).

```
/
├── backend/            # ASP.NET Core solution (Domain/Application/Infrastructure/Api + tests) - planned, follow-up PR
├── frontend/           # React + Vite + TypeScript app - planned, follow-up PR
├── docs/               # architecture, API, database, decisions
├── scripts/            # verify + SonarQube scripts (Git Bash & PowerShell)
└── docker-compose.yml  # local SQL Server
```

See [docs/architecture.md](docs/architecture.md) for the layering details.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) 20+ and npm
- SQL Server: a local instance such as SQL Server Express (recommended), **or** [Docker](https://www.docker.com/) for the optional SQL Server container
- [`dotnet-ef`](https://learn.microsoft.com/ef/core/cli/dotnet) global tool, to apply database migrations

## Getting Started

The steps below describe each part once its PR has landed (see [Roadmap](#roadmap)); they don't all apply at once on a fresh partial checkout.

**Every command block in this README starts at the repository root**, so return there before running the next one.

### Backend

Secrets are never committed. `appsettings.json` only holds non-secret settings and a placeholder connection string; real values go in [.NET user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) for the `TaskManagement.Api` project.

1. **Configure the database connection** - pick one option under [Database](#database) below.
   Keep the **single quotes** around every secret below: Bash and PowerShell then pass characters such as `$` and `!` unchanged. If the value itself contains a single quote, write it as `'\''` in Bash and as `''` in PowerShell. Avoid `"` (Windows PowerShell drops it) and a leading `/` (Git Bash turns it into a file path).
2. **Set the JWT signing key** (random, at least 32 characters):

   ```bash
   dotnet user-secrets set 'Jwt:SigningKey' '<a long random value, at least 32 characters>' --project backend/src/TaskManagement.Api
   ```

   The app refuses to start without it. Issuer, audience and the token lifetime (`Jwt:AccessTokenLifetimeMinutes`, default 60) are in `appsettings.json`.
3. **Set the Admin account credentials** (optional, but needed to use Admin-only endpoints):

   ```bash
   dotnet user-secrets set 'AdminSeed:Email' 'admin@example.com' --project backend/src/TaskManagement.Api
   dotnet user-secrets set 'AdminSeed:Password' '<a password that meets the policy below>' --project backend/src/TaskManagement.Api
   dotnet user-secrets set 'AdminSeed:Name' 'Administrator' --project backend/src/TaskManagement.Api   # optional
   ```

   On startup the app creates the `Admin` and `User` roles and, if both `AdminSeed:Email` and `AdminSeed:Password` are set, an Admin account. **If either secret is missing, no Admin account is seeded** - the app still starts and logs a warning, and any Admin already in the database keeps working. Seeding is create-only: it never overwrites an existing account or promotes an existing non-admin account that happens to use the configured email. If an Admin is created before a later startup failure, it remains in the database; changing `AdminSeed:Password` will not reset its password. For local development when the original password is unavailable, back up any needed data, recreate the local development database, apply migrations with the command below, and restart the API with the intended Admin credentials. This removes all data in that local database; do not use this recovery procedure for production data.
4. **Apply migrations and run**:

   ```bash
   dotnet ef database update --project backend/src/TaskManagement.Infrastructure --startup-project backend/src/TaskManagement.Api
   dotnet dev-certs https --trust   # once per machine, so clients trust the local certificate
   dotnet run --project backend/src/TaskManagement.Api --launch-profile https
   ```

Password policy: 8 to 128 characters with an uppercase letter, a lowercase letter, a digit and a symbol.

The API listens on `https://localhost:7132`. Send credentials and tokens only over HTTPS. The HTTP endpoint (`http://localhost:5063`) is loopback-only for local development and does not encrypt traffic. Update any existing frontend `.env` that uses this HTTP URL so `VITE_API_BASE_URL` is `https://localhost:7132`. `/health` is public; the OpenAPI document at `/openapi/v1.json` is served in Development only. See [docs/api.md](docs/api.md) for the endpoints.

### Frontend _(planned - follow-up PR)_

```bash
cd frontend
npm install
cp .env.example .env   # adjust VITE_API_BASE_URL if needed
npm run dev
```

### Database

#### Option A: local SQL Server Express with Windows Authentication (recommended)

No password is involved - SQL Server trusts your Windows login.

```bash
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'Server=localhost\SQLEXPRESS;Database=TaskManagementDb;Trusted_Connection=True;TrustServerCertificate=True' --project backend/src/TaskManagement.Api
```

`TrustServerCertificate=True` is for local development only (Express uses a self-signed certificate). The `MSSQL$SQLEXPRESS` service must be running and your Windows account needs permission to create databases.

#### Option B: SQL Server in Docker (optional)

For contributors with Docker installed. The container uses a SQL login whose password comes from `.env` (never committed):

```bash
cp .env.example .env   # then set a strong MSSQL_SA_PASSWORD
docker compose up -d
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' 'Server=localhost,<your MSSQL_PORT>;Database=TaskManagementDb;User Id=sa;Password=<your MSSQL_SA_PASSWORD>;TrustServerCertificate=True' --project backend/src/TaskManagement.Api
```

Replace both placeholders with the values from your `.env`. `MSSQL_PORT` is the port Docker publishes on your machine; it is `1433` unless you changed it. If the password contains `$`, put it in single quotes in `.env` as well (`MSSQL_SA_PASSWORD='...'`), otherwise Docker Compose treats `$` as the start of a variable. Avoid `;` in this password, because it separates the parts of a connection string.

Either way, apply migrations with the `dotnet ef database update` command above.

## Running Tests

```bash
# Backend
cd backend
dotnet test TaskManagement.sln

# Frontend (from backend/, go up one level first)
cd ../frontend
npm run test
```

Or run everything at once, in order, stopping at the first failure (`dotnet build` -> `dotnet test` -> `npm run lint` -> `npm run test` -> `npm run build`) from the repo root. Steps are skipped automatically (with a `SKIPPED: ...` line and a summary at the end) when `backend/` or `frontend/` isn't present yet at the current revision.

```bash
# Git Bash
scripts/verify.sh
```
```powershell
# PowerShell
scripts/verify.ps1
```

## Code Quality (SonarQube)

Prerequisites: a reachable SonarQube/SonarCloud server, a `SONAR_TOKEN` environment variable set (never hardcoded; optionally `SONAR_HOST_URL` if not `http://localhost:9000`), and either the `dotnet-sonarscanner` global tool (backend-only or combined checkouts) or the standalone [Sonar Scanner CLI](https://docs.sonarsource.com/sonarqube/latest/analyzing-source-code/scanners/sonarscanner/) (`sonar-scanner`, frontend-only checkouts).

```bash
# Git Bash
scripts/run-sonar.sh
```
```powershell
# PowerShell
scripts/run-sonar.ps1
```

The script adapts to what's present at this revision:
- **Backend-only or combined**: `dotnet-sonarscanner begin` -> backend build/test with coverage -> a frontend coverage run (if `frontend/` is present) -> `dotnet-sonarscanner end`, same as before - `dotnet-sonarscanner` always wraps one real `dotnet build`, so it only runs when `backend/` exists.
- **Frontend-only** (no `backend/` yet): `dotnet-sonarscanner` is **not** used, since it has no `.NET` build to wrap. The script instead runs the standalone `sonar-scanner` CLI, reusing the same project key/exclusions/token/host settings as `-D` arguments. If `sonar-scanner` isn't installed, that analysis step is skipped with an explicit message rather than silently doing nothing or claiming success.
- **Neither present**: the whole run is skipped, same as `scripts/verify.*`.

`dotnet-sonarscanner` does not read `sonar-project.properties`, so there isn't one - every setting (coverage report paths, analysis exclusions for migrations/generated files/`bin`/`obj`/`node_modules`/`dist`) is passed as an explicit `/d:` (or, for the standalone scanner, `-D`) argument in `scripts/run-sonar.sh` / `scripts/run-sonar.ps1`. Coverage reports: backend coverlet `opencover` XML under `backend/tests/**/coverage.opencover.xml`, frontend Vitest `lcov` at `frontend/coverage/lcov.info`.

## Git Workflow

- Branches: `feature/<name>`, `fix/<name>`, `chore/<name>`
- Commits: [Conventional Commits](https://www.conventionalcommits.org/) (`type(scope): summary`), small and atomic - one logical change per commit
- Keep PRs small and focused; resolve all CodeRabbit/reviewer comments before merging
- Never push directly from automation

## Roadmap

- [x] Phase 0a - repo tooling, scripts, docs, conventions (this PR)
- [ ] Phase 0b - backend solution scaffolding - planned, follow-up PR
- [ ] Phase 0c - frontend app scaffolding - planned, follow-up PR
- [ ] Phase 1 - authentication & roles (register/login, Admin/User)
- [ ] Phase 2 - task CRUD (priority, categories, due dates, assignment)
- [ ] Phase 3 - logging & global exception handling
- [ ] Phase 4 - unit tests & SonarQube integration
- [ ] Phase 5 - frontend screens (dashboard, task list, task detail, new/edit task, profile)

## Screenshots

_Coming soon._
