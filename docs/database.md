# Database

## Engine

SQL Server via EF Core (`Microsoft.EntityFrameworkCore.SqlServer`). Locally: SQL Server Express (`localhost\SQLEXPRESS`) with Windows Authentication, or the optional Docker container with a SQL login. The connection string `ConnectionStrings:DefaultConnection` lives in user-secrets - see the README.

Tests use SQLite in-memory instead (`EnsureCreated`, not migrations).

## Schema

`AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>` - Identity tables plus tasks and categories.

| Table | Notes |
| --- | --- |
| `AspNetUsers` | `Id` (GUID), `Name` (required, max 100), `Bio` (max 500), `PhoneNumber` (Identity's column), `AvatarFileName` (max 64; the picture itself is in file storage, never in the database), `CreatedAtUtc` (nullable: unknown for accounts created before it was recorded), `Email`, `PasswordHash` (Identity PBKDF2 hash - never plain text), ... Unique index on `NormalizedEmail`. |
| `AspNetRoles` | `Admin`, `User` |
| `AspNetUserRoles` | user <-> role |
| `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens` | Standard Identity tables, unused for now |
| `Categories` | `Id` (fixed seeded GUIDs), `Name` (required, max 50, unique). Seeded: Work, Personal, Study, Other. |
| `Tasks` | `Id`, `Title` (required, max 200), `Description` (max 2000), `Status` / `Priority` (stored by name, max 20), `DueDate` (`date`, nullable), `CategoryId` (FK, required), `AssignedToUserId` (FK to `AspNetUsers`, nullable), `CreatedByUserId` (FK to `AspNetUsers`), `CreatedAtUtc`, `UpdatedAtUtc`. Indexes on `AssignedToUserId`, `CategoryId`, `CreatedByUserId`, `Status`, `DueDate`. |

All task foreign keys use `ON DELETE RESTRICT` (`NO ACTION`), so a category or user that is still referenced by a task cannot be deleted. The Domain `TaskItem` has no navigation properties; the relationships to `ApplicationUser` are configured in Infrastructure so Domain stays free of Identity/EF types.

## Migrations

Migrations live in `backend/src/TaskManagement.Infrastructure/Persistence/Migrations` and are applied manually (the app does not auto-migrate):

```bash
cd backend
# apply
dotnet ef database update --project src/TaskManagement.Infrastructure --startup-project src/TaskManagement.Api
# add a new one
dotnet ef migrations add <Name> --project src/TaskManagement.Infrastructure --startup-project src/TaskManagement.Api --output-dir Persistence/Migrations
```

| Migration | Contents |
| --- | --- |
| `InitialIdentity` | Identity tables, `Name` column, unique email index |
| `AddTasksAndCategories` | `Categories` (with seed rows) and `Tasks` tables; no changes to Identity tables |
| `AddUserProfileFields` | Adds nullable `Bio`, `AvatarFileName` and `CreatedAtUtc` to `AspNetUsers`; no other changes, no data changes |

## Seed data

Categories (Work, Personal, Study, Other) are inserted by the `AddTasksAndCategories` migration with fixed ids.

`IdentitySeeder` runs once at startup:

1. Creates the `Admin` and `User` roles if missing. Safe when several instances start at once.
2. Creates the Admin account from `AdminSeed:Email` / `AdminSeed:Password` (/ optional `AdminSeed:Name`) in user-secrets.
   - Missing credentials: skipped with a warning; the app still starts.
   - Admin already exists: left unchanged (password is not overwritten).
   - Email belongs to an existing non-admin account: **not** promoted; warning logged.
   - Password rejected by the policy, or longer than the 128 characters login accepts: skipped with a warning.
