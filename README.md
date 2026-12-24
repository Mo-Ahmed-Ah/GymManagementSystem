# Gym Management System

A web application for running a gym: members, trainers, training sessions, membership plans, memberships and session bookings, with role-based access and an English/Arabic interface.

Built with ASP.NET Core MVC on .NET 10, Entity Framework Core with SQL Server, and ASP.NET Core Identity.

## What it does

- **Dashboard** with counts for members, trainers and sessions, and the gym's landing content.
- **Members**: list, add (with photo and a health record), view, edit, delete.
- **Health records**: height, weight, blood type and a note per member.
- **Trainers**: list, add, view, edit, delete. Each trainer has a specialty that decides which session categories they can teach.
- **Plans**: create, view, edit and activate/deactivate membership plans. Plans carry a price, a duration in days and an optional Arabic name and description.
- **Memberships**: give a member an active plan; a member cannot hold two active memberships at once; a membership can be cancelled.
- **Sessions**: create, view, edit and delete training sessions. A session has a category, a trainer, a capacity, a start and end time, and a set of bookings.
- **Bookings**: book a member into a future session, list who is booked, cancel a booking and mark attendance. Booking checks the member's active membership, duplicate bookings and the session's remaining capacity.
- **Accounts**: login, logout, a personal profile page for every signed-in user, editing your own account details, deleting your own account, and an English/Arabic switch.

## Roles

| Role | Can do |
| --- | --- |
| SuperAdmin | Everything below, plus manage members, trainers, plans, memberships, sessions and bookings, and use the recycle bin. |
| Admin | Same management permissions as SuperAdmin: members, trainers, plans, memberships, sessions, bookings, and the recycle bin. |
| Trainer | View the dashboard, members (details and health record), trainers, sessions, plans and bookings. Cannot create, edit or delete members, trainers, plans, memberships or sessions, and cannot cancel or mark attendance on bookings. |
| Member | View the dashboard, their own member record (details and health record), trainers, sessions, plans and bookings. Cannot view other members' records, and cannot create, edit or delete members, trainers, plans, memberships or sessions. Can edit and delete their own account from the profile page. |

Anonymous visitors can only reach the login page.

## Profile and account

Every signed-in user has a profile page (`Account/Profile`) that shows their name, username, email, phone and roles. From there they can:

- **Edit** their own details: first name, last name, email and phone. Email changes go through ASP.NET Identity, so an address that belongs to another account is refused. If the account is linked to a member or trainer record, the record's email is updated with it.
- **Change** their own password: current password, new password, confirmation. A password changed here replaces the temporary password the staff handed over.
- **Delete** their own account. This is a soft delete: the account is deactivated, the user is signed out immediately, the security stamp is rotated so any other open session stops working, and the account can no longer sign in. The last remaining SuperAdmin cannot delete itself.

## Member and trainer logins

Creating a member or a trainer also creates their login, so the person can sign in with the email stored on their record.

**How the account is created.** `AccountProvisioningService` runs right after the record is saved. It creates an ASP.NET Identity user with the record's email as both username and email, copies the name and phone, gives it the `Member` or `Trainer` role, and writes the user id into `Member.ApplicationUserId` or `Trainer.ApplicationUserId`. The link column is what the rest of the app uses: a member can only open their own member record through it.

**The password.** The app generates a random temporary password that satisfies the Identity policy (upper case, lower case, digit, symbol) and shows it once, on the page the staff member lands on after saving, in a highlighted box with the email. It is not stored anywhere in readable form and cannot be shown again. Staff hand it to the person, who signs in and changes it from **Profile → Change Password**. If the box is missed, the account can be reset by deleting the record and creating it again, or by changing the password from the database tooling.

**An email that already has an account.** If a user account with that email already exists and is not linked to another member or trainer, it is linked to the record and its password is left alone; the page says so instead of showing a password. If the email is already linked to another member or trainer record, the record is still saved but no login is created, and the page shows why. Fix the email on the record and use **Create login** on its details page.

**Records that already existed without an account.** Open the member or trainer: the details page shows "This member has no login yet" and a **Create login for this member / trainer** button, which runs the same flow. The members and trainers lists mark every record without a login with a **No login** badge, so they are easy to find.

**Deleting and restoring.** Deleting a member or trainer also disables the linked login (soft delete, security stamp rotated, lockout until the end of time), so a deleted person cannot sign in. Restoring the record from the recycle bin re-enables the login.

## Soft delete

Deletion in this application is a soft delete. Nothing is removed from the database:

- Every entity that derives from `BaseEntity` (members, trainers, sessions, plans, memberships, bookings, health records, categories) and `ApplicationUser` carries `IsDeleted` and `DeletedAt`.
- `GymDbContext` applies a global query filter, so deleted rows disappear from every normal query, list, dropdown and count without touching each query.
- `Repository.DeleteAsync` marks the row instead of removing it; `HardDeleteAsync` exists for cases where a row really has to go.
- Consequence worth knowing: deleting a row also hides rows that point at it through a required relationship. Deleting a trainer, for example, hides that trainer's sessions from the session list, because a session's trainer is required. A trainer with future sessions cannot be deleted at all.
- Staff can bring records back from the recycle bin (see below).

## Recycle bin (restore)

`RecycleBin/Index` is a staff screen (SuperAdmin and Admin only, linked from the main menu) that lists soft-deleted accounts, members, trainers, sessions, plans, memberships and bookings with when each was deleted, and a Restore button per row. Restoring clears `IsDeleted` and `DeletedAt` on that row.

What restoring does and refuses:

| Record | Restoring | Refused when |
| --- | --- | --- |
| Account | Clears the delete flags and the lockout, so the account can sign in again. | Never; the email and username are still on the row, so no conflict is possible. |
| Member | Restores the member and their health record together. | Never. |
| Trainer | Restores the trainer; their sessions become editable again. | Never. |
| Session | Restores the session. | Its trainer is still deleted, or its category is deleted. |
| Plan | Restores the plan. | Never. |
| Membership | Restores the membership. | The member is still deleted, or the member already has another active membership. |
| Booking | Restores the booking. | The member or session is still deleted, the session's trainer is still deleted, the session has already started, the member is already booked on it, the session is full, or the member has no active membership. |

Restore one level at a time: a booking needs its member, its session and that session's trainer back first.

### Sessions of a deleted trainer

Deleting a trainer does not hide their sessions from staff. SuperAdmin and Admin still see those sessions in the session list, marked "Trainer deleted" and read only: the Edit and Delete actions refuse, and the list shows a read-only note instead of the buttons. Trainers and Members do not see them. The session detail page still loads, with the deleted trainer's name.

## Tech stack

- ASP.NET Core MVC, .NET 10 (`net10.0`)
- Entity Framework Core 9.0.21 with SQL Server
- ASP.NET Core Identity (cookie authentication, four roles)
- AutoMapper for view-model mapping
- FluentValidation for form validation, with localized messages
- Serilog for logging (console in Development, rolling files otherwise)
- Repository + Unit of Work over EF Core
- Localization with `.resx` resources for `en-US` and `ar-EG`, including right-to-left layout

## Architecture

Three projects, one solution (`GymManagementSystem.slnx`):

```
GymManagementSystem.MVC   Presentation: controllers, Razor views, wwwroot, Program.cs, DI extensions
GymManagementSystem.BLL   Business: services, view models, validators, mapping profiles, localization helpers
GymManagementSystem.DAL   Data: EF Core context, models, configurations, migrations, repositories, seed data
```

Layering: controllers call BLL services, services work through the unit of work and repositories, repositories use EF Core. Services return a `Result`/`Result<T>` object carrying success, a message and a kind (validation, not found, conflict, locked account), so controllers can turn failures into the right page instead of an exception.

Data model in short: a `Member` has one `HealthRecord` and many `MemberShip` rows; a `MemberShip` points at a `Plan`; a `Session` belongs to a `Trainer` and a `Category`; `MemberSession` is the booking row joining a member to a session.

## Running it locally

Prerequisites:

- .NET 10 SDK
- SQL Server reachable from your machine (LocalDB, Express, Developer or a server)

Steps:

```bash
git clone https://github.com/Mo-Ahmed-Ah/GymManagementSystem.git
cd GymManagementSystem

# 1. Point the app at your SQL Server.
#    Either edit ConnectionStrings:DefConnection in GymManagementSystem.MVC/appsettings.json
#    or set an environment variable (recommended, keeps the string out of the repo):
export ConnectionStrings__DefConnection="Server=localhost;Database=GymDb;Trusted_Connection=True;TrustServerCertificate=True;"

# 2. Restore and run.
dotnet restore GymManagementSystem.slnx
dotnet run --project GymManagementSystem.MVC
```

The app applies pending EF Core migrations and seeds data on startup, then serves on the URL printed in the console. If the database cannot be reached, startup fails with a `SqlException` and the reason is written to `Logs/`.

Seeded on first run:

- the four roles
- the demo accounts listed below
- four membership plans, read from `GymManagementSystem.MVC/wwwroot/SeedData/PlanModel/plans.json`

Nothing else is seeded: the app starts with no members, trainers, sessions, memberships or bookings.

### Migrations

The EF Core tools work through `GymDbContextFactory`, which reads `GYM_DB_CONNECTION` (or falls back to a local default) so migrations can be created without starting the web app:

```bash
dotnet ef migrations add <Name> --project GymManagementSystem.DAL --startup-project GymManagementSystem.MVC
dotnet ef database update --project GymManagementSystem.DAL --startup-project GymManagementSystem.MVC
```

### Configuration

| Setting | Where | Notes |
| --- | --- | --- |
| `ConnectionStrings:DefConnection` | `appsettings.json`, or the `ConnectionStrings__DefConnection` environment variable | Required. The value in the repo points at a local SQL Server instance with Windows authentication, so it only works as-is on a Windows machine with a default instance. |
| Serilog sinks and levels | `appsettings.json` | Console plus rolling files under `Logs/`. |
| Supported cultures | `AddDependencyInjection.AddLocalizationPipeline` | `en-US` and `ar-EG`. |

## Demo accounts

These accounts are created by `IdentityDataSeeding` on first run, and they are the same accounts used on the public demo deployment:

| Role | Email | Password |
| --- | --- | --- |
| SuperAdmin | Ahmed@gmail.com | P@ssw0rd |
| Admin | MostafHany@gmail.com | P@ssw0rd |
| Trainer | ahmed77773330@gmail.com | P@ssw0rd |
| Member | ahmed78773330@gmail.com | P@ssw0rd |

**These are demo accounts for a public demo site.** The password is in this repository on purpose so anyone can look around, which also means anyone can sign in as SuperAdmin. Do not reuse this seeding, or these passwords, for a real deployment: change the seeded password and remove it from the source before putting real data in the database.

## What works today

Everything listed under "What it does" above is implemented and works: authentication, the four roles and their permissions, member and trainer logins created with the record, member and trainer management with photos and health records, plans with activation, memberships with the single-active-plan rule, sessions with capacity and category/trainer matching, bookings with membership, duplicate and capacity checks, attendance, the dashboard counts, and the English/Arabic switch with right-to-left layout.

## Limitations

- No self-registration and no "forgot password" flow: a forgotten password has to be reset by an administrator. Signed-in users can change their own password from the profile page.
- A temporary password is shown only once, on the page after the record is saved. Nothing in the app can show it again; there is no "reset this person's password" button yet.
- The recycle bin lists deleted records by type only; there is no search, no paging and no audit trail of who deleted what.
- A soft-deleted account keeps its email and username reserved, because the row still exists and Identity still enforces uniqueness on it. Re-registering with the same email needs the row cleaned up or the address changed in the database.
- No email sending.
- Plan names and descriptions are entered in English and Arabic; if the Arabic fields are empty the English text is shown in both languages.
- Photos are stored on disk under `MemberPhotos/`, not in a blob store, so they do not survive a redeploy that wipes the file system.
- No automated tests in the solution.

## Project structure

```
GymManagementSystem.MVC/
  Controllers/        Account (login, profile, edit profile, delete account), Home, Members, Trainers, Plans, Memberships, Sessions, Booking, RecycleBin
  Views/              Razor views per controller, shared layout, localization partials
  Extensions/         Dependency injection, localization pipeline, seeding entry point
  Resources/          SharedResource.en-US.resx, SharedResource.ar-EG.resx
  wwwroot/            CSS, JS, images, seed JSON
GymManagementSystem.BLL/
  Services/           One service per area, each with an interface
  ViewModels/         View models per area
  ViewModelValidators/ FluentValidation validators
  MappingProfiles/    AutoMapper profiles
  Localization/       Localized validator base class and messages
GymManagementSystem.DAL/
  Models/             Entities, enums, Identity user
  Data/Contexts/      GymDbContext and the design-time factory
  Data/Configurations/ EF Core entity configurations
  Data/Migrations/    EF Core migrations
  DataSeed/           Identity, role and plan seeding
  Repositories/       Generic repository, specific repositories, unit of work
```

## License

No license file is included.
