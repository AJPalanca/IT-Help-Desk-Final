# IT Help Desk — Architecture

This document describes the technical architecture **as implemented** in the repository. It describes only components that exist in the code. Design decisions are recorded in the ADRs, and requirements are in the specification.

**Related documents:** [README](../README.md) · [SPEC.md](SPEC.md) · [CONTEXT.md](../CONTEXT.md) · [TEST-REPORT.md](TEST-REPORT.md) · [ADR 0001](adr/0001-shared-access-without-authentication.md) · [ADR 0002](adr/0002-direct-dbcontext-in-pagemodels.md)

---

## Contents

1. [Overview](#1-overview)
2. [Technology stack](#2-technology-stack)
3. [System architecture](#3-system-architecture)
4. [Application layers and responsibilities](#4-application-layers-and-responsibilities)
5. [Direct AppDbContext usage in PageModels](#5-direct-appdbcontext-usage-in-pagemodels)
6. [Domain model and data](#6-domain-model-and-data)
7. [Ticket status lifecycle](#7-ticket-status-lifecycle)
8. [Database migrations and seed data](#8-database-migrations-and-seed-data)
9. [Data flows](#9-data-flows)
10. [Dashboard query behavior](#10-dashboard-query-behavior)
11. [Input validation and security controls](#11-input-validation-and-security-controls)
12. [Error handling](#12-error-handling)
13. [Testing architecture](#13-testing-architecture)
14. [Architectural decisions and trade-offs](#14-architectural-decisions-and-trade-offs)

---

## 1. Overview

The application is a single ASP.NET Core Razor Pages web project, `ITHelpDesk`, that runs locally and stores data in a SQLite file through Entity Framework Core. A separate MSTest project, `ITHelpDesk.Tests`, references the web project. Both are in the solution file `ITHelpDesk.slnx`.

Key characteristics:

- **Server-rendered pages.** Each page is a Razor view (`.cshtml`) with a PageModel class (`.cshtml.cs`). There is no client-side framework and no API.
- **Two-tier data access.** PageModels use the EF Core `AppDbContext` directly. There is no service, repository, or Unit of Work layer ([ADR 0002](adr/0002-direct-dbcontext-in-pagemodels.md)).
- **Rich entity for business rules.** Ticket creation defaults and status transition rules live in the `Ticket` entity as pure C#.
- **No authentication.** All pages and actions are available to everyone ([ADR 0001](adr/0001-shared-access-without-authentication.md)).
- **Self-initializing database.** Migrations and demo data are applied automatically at startup.

## 2. Technology stack

| Concern | Technology | Where it is defined |
|---|---|---|
| Language and runtime | C#, .NET 10 (`net10.0`), nullable reference types and implicit usings enabled | `ITHelpDesk/ITHelpDesk.csproj` |
| Web framework | ASP.NET Core Razor Pages (`Microsoft.NET.Sdk.Web`) | `ITHelpDesk.csproj`, `Program.cs` |
| Object-relational mapper | Entity Framework Core 10.0.15 (`Microsoft.EntityFrameworkCore.Sqlite`; `Microsoft.EntityFrameworkCore.Design` for design-time migrations) | `ITHelpDesk.csproj` |
| Database | SQLite file `helpdesk.db` (connection string `Data Source=helpdesk.db`) | `appsettings.json` |
| Migrations tooling | `dotnet-ef` 10.0.15 local tool | `dotnet-tools.json` |
| Front end | Bootstrap 5.3.3, jQuery 3.7.1, jQuery Validation and jQuery Validation Unobtrusive, served from `wwwroot/lib` | `Pages/Shared/_Layout.cshtml`, `_ValidationScriptsPartial.cshtml` |
| Testing | MSTest 4.0.2, with method-level parallelization | `ITHelpDesk.Tests/ITHelpDesk.Tests.csproj`, `MSTestSettings.cs` |

No other NuGet packages, external services, or JavaScript frameworks are used.

## 3. System architecture

```mermaid
flowchart LR
    Browser["Web browser<br/>(Bootstrap 5, jQuery Validation)"]

    subgraph App["ITHelpDesk (ASP.NET Core Razor Pages, Kestrel)"]
        direction TB
        Pipeline["Middleware pipeline<br/>exception handler (non-Development) · status code pages ·<br/>HTTPS redirection · routing · static assets"]
        Pages["Razor Pages<br/>(.cshtml views + PageModels)<br/>Index · Tickets/Create · Tickets/Index · Tickets/Details<br/>Guides/Index · Guides/Details · StatusCode · Error"]
        Helpers["Page helpers<br/>TicketInputModel · TicketDisplay"]
        Domain["Domain model<br/>Ticket · TroubleshootingGuide · enums"]
        Ctx["AppDbContext<br/>(EF Core, scoped via DI)"]
        Startup["Startup (Program.cs)<br/>Database.Migrate() · SeedData"]
    end

    DB[("SQLite<br/>helpdesk.db")]
    Tests["ITHelpDesk.Tests (MSTest)<br/>in-memory SQLite"]

    Browser -->|"HTTP GET / POST<br/>(antiforgery token on POST)"| Pipeline
    Pipeline --> Pages
    Pages --> Helpers
    Pages -->|"Ticket.Create / ChangeStatus /<br/>GetAllowedTransitions"| Domain
    Pages -->|"constructor injection"| Ctx
    Ctx -->|"LINQ translated to SQL"| DB
    Startup --> Ctx
    Ctx -.->|"maps rows to entities"| Domain
    Tests -.->|"construct PageModels with<br/>AppDbContext directly"| Pages
```

### Request pipeline

`Program.cs` configures the following, in order:

1. `AddRazorPages()` and `AddDbContext<AppDbContext>(UseSqlite(...))` service registration.
2. At startup, inside a service scope: `db.Database.Migrate()`, then `SeedData.SeedDemoTicketsAsync(db, DateTime.UtcNow)`.
3. Outside Development only: `UseExceptionHandler("/Error")` and `UseHsts()`.
4. `UseStatusCodePagesWithReExecute("/StatusCode/{0}")` for friendly status-code pages.
5. `UseHttpsRedirection()`, `UseRouting()`, `UseAuthorization()` (template default; no authorization policies are defined), `MapStaticAssets()`, and `MapRazorPages().WithStaticAssets()`.

### Pages and routes

| Route | Page (under `ITHelpDesk/Pages/`) | Handlers | Purpose |
|---|---|---|---|
| `/` | `Index.cshtml(.cs)` | `OnGetAsync` | IT Help Desk Dashboard (stretch S-1) |
| `/Tickets/Create` | `Tickets/Create.cshtml(.cs)` | `OnGet`, `OnPostAsync` | Submit a ticket |
| `/Tickets` | `Tickets/Index.cshtml(.cs)` | `OnGetAsync` | Ticket list with search and filters |
| `/Tickets/Details/{id:int}` | `Tickets/Details.cshtml(.cs)` | `OnGetAsync`, `OnPostAsync` | Ticket details and status update |
| `/Guides` | `Guides/Index.cshtml(.cs)` | `OnGetAsync` | Guide list with category filter |
| `/Guides/Details/{id:int}` | `Guides/Details.cshtml(.cs)` | `OnGetAsync` | Guide details |
| `/StatusCode/{code:int}` | `StatusCode.cshtml(.cs)` | `OnGet`, `OnPost` | Friendly 404 and other status-code pages (re-executed) |
| `/Error` | `Error.cshtml(.cs)` | `OnGet` | Friendly error page outside Development |

## 4. Application layers and responsibilities

The application is intentionally thin. Its logical layers map directly to folders:

| Layer | Location | Responsibility | Depends on |
|---|---|---|---|
| Presentation (views) | `Pages/**/*.cshtml`, `Pages/Shared/` | HTML markup, Bootstrap layout, tag helpers, HTML encoding of all output | PageModels, `TicketDisplay` |
| Page logic (PageModels) | `Pages/**/*.cshtml.cs` | Bind input, validate, run EF Core queries, call domain methods, save changes, choose the result (page, redirect, 404) | `AppDbContext`, domain model |
| Page helpers | `Pages/Tickets/TicketInputModel.cs`, `Pages/Tickets/TicketDisplay.cs` | Submission input model with validation attributes; shared display names, badge classes, and date format | Domain enums and constants |
| Domain model | `Models/` | `Ticket` (creation, status rules), `TroubleshootingGuide`, and the `TicketCategory`, `TicketPriority`, `TicketStatus` enums | Nothing (pure C#) |
| Data access | `Data/AppDbContext.cs` | Entity configuration, enum-to-string conversion, UTC conversion, guide `HasData` seeding | EF Core, domain model |
| Data seeding | `Data/SeedData.cs`, `Data/GuideSeedData.cs` | Demo ticket seeder (startup) and guide seed data (migrations) | `AppDbContext`, domain model |
| Schema | `Migrations/` | EF Core migrations and model snapshot | EF Core |
| Composition root | `Program.cs` | Dependency injection registration, startup migration and seeding, middleware pipeline | All of the above |

`TicketDisplay` is shared by the dashboard, ticket list, ticket details, and guide pages, so display names (for example `In Progress`, `Account/Access`), badge colors, and date formatting are consistent everywhere.

## 5. Direct AppDbContext usage in PageModels

Following [ADR 0002](adr/0002-direct-dbcontext-in-pagemodels.md), every page that needs data receives `AppDbContext` through a C# primary constructor:

```csharp
public class DetailsModel(AppDbContext db) : PageModel
```

- `AppDbContext` is registered with `AddDbContext`, which gives it a **scoped** lifetime: one context per HTTP request.
- Each query lives in the PageModel that uses it. There are no shared query classes.
- All page handlers use asynchronous EF Core methods (`ToListAsync`, `FirstOrDefaultAsync`, `SaveChangesAsync`).
- Read-only queries use `AsNoTracking()`. The status update POST loads the ticket **with** tracking, so that `SaveChangesAsync` persists the change made by `ChangeStatus`.
- PageModels never set ticket fields directly. They call `Ticket.Create` and `Ticket.ChangeStatus`, so business rules cannot be bypassed.

Because the dependency is a constructor parameter, the automated tests construct each PageModel with an `AppDbContext` connected to an in-memory SQLite database (see [§13](#13-testing-architecture)).

## 6. Domain model and data

### 6.1 Entity structure

```mermaid
erDiagram
    Tickets {
        int Id PK "auto-increment"
        string Title "required, max 100"
        string Description "required, max 2000"
        string RequesterName "required, max 100"
        string RequesterEmail "required, max 200"
        string Category "TicketCategory enum as text, max 20"
        string Priority "TicketPriority enum as text, max 20"
        string Status "TicketStatus enum as text, max 20"
        datetime CreatedAt "UTC"
        datetime UpdatedAt "UTC"
    }
    TroubleshootingGuides {
        int Id PK "fixed IDs 1-6 (HasData)"
        string Title "required, max 150"
        string Category "TicketCategory enum as text, max 20"
        string Summary "required, max 300"
        string Content "required, plain text"
    }
```

**Relationships:** there are **none**. The two tables have no foreign keys. They share only the `TicketCategory` enum, whose values are stored as the same text in both tables. Category, Priority, and Status are C# enums stored as readable strings (`HasConversion<string>()`); there are no lookup tables. EF Core also maintains its own `__EFMigrationsHistory` table.

### 6.2 Enums

| Enum | Values (display name) |
|---|---|
| `TicketCategory` | `Hardware`, `Software`, `Network`, `AccountAccess` ("Account/Access"), `Other` |
| `TicketPriority` | `Low`, `Medium`, `High` |
| `TicketStatus` | `Open`, `InProgress` ("In Progress"), `Resolved`, `Closed` |

Display names come from `[Display(Name = ...)]` attributes and are read by `TicketDisplay.Name`.

### 6.3 Ticket (`Models/Ticket.cs`)

| Field | Type | Set by | Notes |
|---|---|---|---|
| `Id` | `int` | Database | Primary key, displayed as `#13` |
| `Title` | `string` | Requester | Max `Ticket.TitleMaxLength` (100) |
| `Description` | `string` | Requester | Max `Ticket.DescriptionMaxLength` (2000); line breaks stored as `\n` |
| `RequesterName` | `string` | Requester | Max 100 |
| `RequesterEmail` | `string` | Requester | Max 200 |
| `Category` | `TicketCategory` | Requester | |
| `Priority` | `TicketPriority` | Requester | |
| `Status` | `TicketStatus` | System | `Open` on creation; changed only by `ChangeStatus` |
| `CreatedAt` | `DateTime` (UTC) | System | Set on creation |
| `UpdatedAt` | `DateTime` (UTC) | System | Equals `CreatedAt` on creation; updated on each valid status change |

The entity protects its own state:

- **Every property has a private setter**, and the parameterless constructor is private (used only by EF Core when reading from the database).
- `Ticket.Create(title, description, requesterName, requesterEmail, category, priority, utcNow)` is the **only** way to create a ticket. It sets `Status = Open` and `CreatedAt = UpdatedAt = utcNow`.
- `Ticket.GetAllowedTransitions(status)` returns the allowed next statuses from a static dictionary.
- `ticket.ChangeStatus(newStatus, utcNow)` applies a transition or throws `InvalidOperationException` (see [§7](#7-ticket-status-lifecycle)).
- Time is always passed in as `utcNow` rather than read from the clock, which makes the rules deterministic in tests.

The length limits are `public const` fields on the entity. They are reused by `AppDbContext` (column lengths) and by `TicketInputModel` (validation attributes), so there is one source for each limit.

### 6.4 TroubleshootingGuide (`Models/TroubleshootingGuide.cs`)

A simple read-only article with public setters: `Id`, `Title` (max 150), `Category`, `Summary` (max 300), and `Content` (plain text with numbered steps separated by line breaks). Guides have no create, edit, or delete pages; they exist only through seed data.

### 6.5 Time handling

- All timestamps are stored in UTC. The startup seeder, submission, and status update all pass `DateTime.UtcNow`.
- SQLite does not store `DateTimeKind`, so `AppDbContext` applies a value converter that marks `CreatedAt` and `UpdatedAt` as `DateTimeKind.Utc` when they are read back.
- `TicketDisplay.FormatDate` converts to the **server's** local time with the format `MMM d, yyyy h:mm tt` (for example `Dec 3, 2026 2:15 PM`).

## 7. Ticket status lifecycle

```mermaid
stateDiagram-v2
    [*] --> Open : Ticket.Create
    Open --> InProgress : start work
    InProgress --> Resolved : fix applied
    Resolved --> Closed : confirm fix
    Resolved --> InProgress : reopen
    Closed --> [*]

    note right of Closed
        Final. GetAllowedTransitions(Closed) is empty
        and the status form is hidden.
    end note
```

| From | Allowed to |
|---|---|
| `Open` | `InProgress` |
| `InProgress` | `Resolved` |
| `Resolved` | `Closed`, `InProgress` |
| `Closed` | *(none)* |

`Ticket.ChangeStatus(newStatus, utcNow)` behaves as follows:

| Request | Result |
|---|---|
| `newStatus` equals the current status | No-op. Nothing changes, including `UpdatedAt`. |
| `newStatus` is an allowed target | `Status = newStatus` and `UpdatedAt = utcNow`. |
| Anything else (skipping a step, moving backwards other than reopen, any change from `Closed`) | Throws `InvalidOperationException`. The ticket is unchanged. |

The rules are enforced in the entity, not only in the user interface. The details page only offers allowed targets, but a tampered POST still reaches `ChangeStatus` and is rejected there.

## 8. Database migrations and seed data

### 8.1 Migrations

| Migration | Contents |
|---|---|
| `20261203002450_InitialCreate` | Creates the `Tickets` table |
| `20261204000636_AddTroubleshootingGuides` | Creates the `TroubleshootingGuides` table and inserts the six guides (`HasData`) |

Migrations and `AppDbContextModelSnapshot.cs` are tracked in Git. Database files (`*.db`, `*.db-journal`, `*.db-wal`, `*.db-shm`) are excluded by `.gitignore`.

At startup, `Program.cs` calls `db.Database.Migrate()` synchronously before the application starts handling requests. On a new machine this creates `helpdesk.db` and applies both migrations. On later runs it applies only migrations that have not been applied yet (none, once the database is current).

### 8.2 Seed data

| Data | Mechanism | Why this mechanism |
|---|---|---|
| 6 troubleshooting guides (`Data/GuideSeedData.cs`) | EF Core `HasData` in `AppDbContext.OnModelCreating`, captured in the `AddTroubleshootingGuides` migration | The content is fixed with stable IDs 1–6, so it belongs in the schema history and is inserted exactly once. |
| 12 demo tickets (`Data/SeedData.cs`) | `SeedData.SeedDemoTicketsAsync(db, utcNow)` after `Migrate()` | Timestamps are relative to "now", which `HasData` cannot express. |

`SeedDemoTicketsAsync` returns immediately if **any** ticket exists (`AnyAsync`), so it never inserts over, modifies, or deletes existing data. The demo tickets are built through `Ticket.Create` and reach their statuses through `ChangeStatus` with allowed transitions only, so the seed data obeys the same business rules as real tickets. They cover every category, priority, and status (3 tickets per status), and all requester emails use the reserved `@example.com` domain.

## 9. Data flows

### 9.1 Ticket submission

```mermaid
sequenceDiagram
    actor User
    participant Browser
    participant Create as Tickets/Create<br/>(CreateModel)
    participant Input as TicketInputModel
    participant Ticket as Ticket entity
    participant Db as AppDbContext
    participant SQLite as SQLite (helpdesk.db)
    participant Details as Tickets/Details<br/>(DetailsModel)

    User->>Browser: Open /Tickets/Create
    Browser->>Create: GET /Tickets/Create
    Create-->>Browser: Form with antiforgery token (Priority defaults to Medium)
    User->>Browser: Fill in fields, select Submit Ticket
    Browser->>Browser: jQuery unobtrusive validation
    Browser->>Create: POST form fields + antiforgery token
    Note over Create: Antiforgery token validated by the framework<br/>(missing or invalid token → 400)
    Create->>Input: Model binding (CRLF → LF in Description)<br/>and data-annotation validation
    alt ModelState invalid
        Create-->>Browser: Same page, input preserved, per-field messages
    else ModelState valid
        Create->>Ticket: Ticket.Create(trimmed fields, category, priority, DateTime.UtcNow)
        Ticket-->>Create: New ticket (Status = Open, CreatedAt = UpdatedAt)
        Create->>Db: Tickets.Add(ticket)
        Create->>Db: SaveChangesAsync()
        Db->>SQLite: INSERT INTO Tickets
        SQLite-->>Db: Generated Id
        Create->>Create: TempData SuccessMessage set (ticket number N)
        Create-->>Browser: 302 redirect to /Tickets/Details/N
        Browser->>Details: GET /Tickets/Details/N
        Details->>Db: AsNoTracking FirstOrDefaultAsync(Id = N)
        Db->>SQLite: SELECT
        Details-->>Browser: Ticket details + success message
    end
```

Key points:

- The form binds to `TicketInputModel`, not to `Ticket`. The input model exposes only the six requester-entered fields, so `Id`, `Status`, `CreatedAt`, and `UpdatedAt` cannot be posted (overposting protection).
- The `Description` setter normalizes `\r\n` to `\n` during model binding, before validation, so the server counts line breaks the same way the browser does (defect D-1 in [TEST-REPORT.md](TEST-REPORT.md#9-defects-identified-and-corrected)).
- Text fields are trimmed before `Ticket.Create`.
- The success message travels in `TempData` across the redirect. The **Post-Redirect-Get** pattern means refreshing the details page does not resubmit the form.

### 9.2 Ticket status update

1. `GET /Tickets/Details/{id}` loads the ticket with `AsNoTracking()`. If it is not found, the handler returns `NotFound()`. Otherwise the page shows the ticket, and the dropdown is filled from `Ticket.GetAllowedTransitions(ticket.Status)`. For a Closed ticket the form is not rendered.
2. The user selects a status and submits. The POST carries only `NewStatus` and the antiforgery token.
3. `OnPostAsync(id)` reloads the ticket **with tracking** from the database, so it always works from the current status, never the status shown in a possibly stale form. An unknown id returns 404.
4. If `NewStatus` is missing, unparseable, or not a defined `TicketStatus` value, the page is redisplayed with "Please select a valid new status." The entity is never called.
5. Otherwise `ticket.ChangeStatus(newStatus, DateTime.UtcNow)` is called:
   - **`InvalidOperationException`:** the page is redisplayed with a validation message (a closed-ticket message or "A ticket that is X cannot be moved to Y…"). Nothing is saved.
   - **Same status (no-op):** nothing is saved. `TempData["InfoMessage"]` = "The ticket is already X. No changes were made."
   - **Valid transition:** `SaveChangesAsync()` issues an `UPDATE` for `Status` and `UpdatedAt`. `TempData["SuccessMessage"]` = "Status updated to X."
6. For the last two cases the handler redirects to `GET /Tickets/Details/{id}` (Post-Redirect-Get), which shows the message.

### 9.3 Ticket list query

`Tickets/Index` builds one composable `IQueryable` from the query-string parameters `search`, `status`, and `category`:

1. Blank searches and undefined enum values (for example `?status=99`) are ignored.
2. `status` and `category` add `Where` equality filters.
3. `search` matches `Title` or `RequesterName` using `ToLower().Contains(...)`, which EF Core translates to SQL using SQLite's `lower()` function, with the search term passed as a **parameter**. The term is compared in two forms (full Unicode lower case, and ASCII-only lower case) because SQLite's `lower()` folds only ASCII letters (defect D-2).
4. Results are ordered by `CreatedAt` descending, then `Id` descending, and read with `AsNoTracking().ToListAsync()`.

Because the filters are GET query-string parameters, any result set is bookmarkable.

### 9.4 Guide queries

`Guides/Index` optionally filters by `category` (undefined values ignored) and orders by `Id`. `Guides/Details` loads one guide by id with `AsNoTracking()` and returns 404 if it does not exist. Guide content is rendered as encoded plain text with `white-space: pre-line` to keep the step line breaks.

## 10. Dashboard query behavior

The home PageModel (`Pages/Index.cshtml.cs`) calculates all statistics live on every request, with two asynchronous, read-only (`AsNoTracking`) queries:

1. **Grouped counts.** `GroupBy(Status, Category, Priority)` with `Count()`. This returns at most 4 × 5 × 3 = 60 rows. The PageModel sums them in memory to get:
   - the total number of tickets;
   - the count for every status (statuses with no tickets are included as 0);
   - the number of active tickets (status not `Closed`);
   - active counts for every category and every priority (zero rows included).

   Because every figure comes from the same result set, all counts on the page are consistent with each other.
2. **Recent tickets.** The five newest tickets, ordered by `CreatedAt` descending then `Id` descending, the same ordering as the ticket list.

`PercentOfActive(count)` calculates each row's share of active tickets, rounded to a whole number (0 when there are no active tickets). Nothing is cached or hard-coded, and the dashboard never modifies data. The summary cards link to `/Tickets` and `/Tickets?status=…`, reusing the ticket list's existing filter instead of adding new routes. Progress bars are plain Bootstrap components; no charting library is used.

## 11. Input validation and security controls

The application is a local prototype with fictional data and no authentication. The controls below are the baseline required by SPEC NFR-5 and NFR-6.

| Control | Implementation |
|---|---|
| Server-side validation | Data annotations on `TicketInputModel`: `[Required]`, `[StringLength]` (limits taken from `Ticket` constants), `[EmailAddress]`. `CreateModel.OnPostAsync` checks `ModelState.IsValid` before creating a ticket. |
| Client-side validation | jQuery Validation with unobtrusive adapters, loaded through `_ValidationScriptsPartial` on the Create page. The tag helpers generate `data-val-*` attributes from the same annotations, so client and server rules match. Client-side validation is a convenience only; the server always re-validates. |
| Enum validation | Model binding rejects undefined or unparseable enum values for Category and Priority. The status POST also checks `Enum.IsDefined`. The list and guide pages ignore undefined filter values. |
| Business-rule enforcement | Status transitions are enforced by `Ticket.ChangeStatus`, not only by the dropdown. The POST reloads the ticket from the database before applying the change. |
| Overposting protection | Submission binds only `TicketInputModel`. `Ticket` has private setters. The details page binds only `NewStatus`. |
| Cross-site request forgery | Razor Pages validates antiforgery tokens on POST by default; the `<form method="post">` tag helper emits the token. A POST without a token returns 400. `Error` and `StatusCode` use `[IgnoreAntiforgeryToken]` because they are re-executed error pages. |
| Output encoding (XSS) | All user and guide content is rendered with Razor's default HTML encoding. `Html.Raw` is not used. Line breaks are displayed with CSS `white-space: pre-line`, not by inserting HTML. |
| SQL injection | All queries are LINQ translated by EF Core with parameters. No raw SQL is used. Search wildcards `%` and `_` are treated literally. |
| Error information disclosure | Outside Development, unhandled exceptions show a friendly page with only a Request ID. EF Core sensitive-data logging is off (default). |
| Secrets | None. The only connection string is a local file path. |
| Transport | `UseHttpsRedirection()` redirects to HTTPS when an HTTPS endpoint is configured (the `https` launch profile). HSTS is enabled outside Development. |

**Not implemented (out of scope):** authentication, authorization, rate limiting, concurrency tokens, and production hardening. See [§14](#14-architectural-decisions-and-trade-offs).

## 12. Error handling

| Situation | Handling | User sees |
|---|---|---|
| Invalid form input | `ModelState` errors; page redisplayed | Per-field messages, input preserved |
| Invalid, missing, or tampered status value | Model error on `NewStatus`; page redisplayed | Red message on the details page; ticket unchanged |
| Disallowed transition | `InvalidOperationException` from `ChangeStatus` caught in `DetailsModel.OnPostAsync` | Red validation message; nothing saved |
| Unknown ticket or guide id (GET or POST) | Handler returns `NotFound()`; `UseStatusCodePagesWithReExecute` re-executes `/StatusCode/404`, keeping the 404 status code | Friendly "Page not found" page with links |
| Unknown URL | Same status-code re-execution | Friendly "Page not found" page |
| Unhandled exception, outside Development | `UseExceptionHandler("/Error")` | Friendly "Something went wrong" page with a Request ID, no exception details |
| Unhandled exception, in Development | ASP.NET Core developer exception page (framework default) | Technical details, for the developer |

Expected failures (validation and business-rule violations) are handled explicitly and never surface as unhandled exceptions.

## 13. Testing architecture

`ITHelpDesk.Tests` is an MSTest project that references `ITHelpDesk`. It contains **184 automated tests** in 10 test classes, all passing. MSTest runs test methods in parallel (`[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]`); each database test uses its own isolated database.

| Layer | Approach | Test classes |
|---|---|---|
| Unit tests | Pure C#, no database. Business rules on `Ticket` (including data-driven `[DataRow]` transition matrices), input-model validation through `Validator`, `TicketDisplay`, and seed data content. | `TicketTests`, `TicketInputModelTests`, `TicketDisplayTests`, unit cases in `SeedDataTests` and `GuideSeedDataTests` |
| PageModel and query tests | Each test opens a `SqliteConnection("Data Source=:memory:")`, creates an `AppDbContext` on it, applies the real migrations with `MigrateAsync()`, constructs the PageModel directly, calls its handler (for example `OnGetAsync`, `OnPostAsync`), and checks the result and the data. Two persistence tests (`SubmittedTicket_PersistsAcrossRestart_WithFileDatabase` and `StatusChange_PersistsAcrossRestart_WithFileDatabase`) use uniquely named temporary database files to simulate a restart. | `SubmitTicketPageTests`, `TicketListPageTests`, `TicketStatusUpdatePageTests`, `GuidePageTests`, `DashboardPageTests`, database cases in `SeedDataTests` and `GuideSeedDataTests` |
| Manual and HTTP verification | Not automated. Rendered markup was checked with ad hoc HTTP scripts against an isolated copy of the application and database; visual layout, client-side validation, and responsive behavior were checked manually in a browser by the developer. | None (see [TEST-REPORT.md](TEST-REPORT.md)) |

Using real SQLite (rather than the EF Core in-memory provider) means the tests exercise the same SQL translation, string conversions, and case-sensitivity behavior as the running application. The PageModel tests do not render HTML, so there are **no automated browser (end-to-end) tests**.

## 14. Architectural decisions and trade-offs

| Decision | Rationale | Trade-off |
|---|---|---|
| **Razor Pages** rather than MVC or a SPA | Page-focused, server-rendered; each page's view and logic sit together; built-in antiforgery and validation | Less suited to rich client-side interaction |
| **Direct `AppDbContext` in PageModels** ([ADR 0002](adr/0002-direct-dbcontext-in-pagemodels.md)) | About seven simple pages; EF Core `DbContext` already acts as repository and unit of work; fewer files and less indirection | If query logic is later duplicated across pages, a thin service layer should be extracted |
| **Business rules on the `Ticket` entity** | Rules are enforced wherever a ticket is changed, and are unit tested without a database | The entity uses private setters and a factory method, which is slightly more ceremony than a plain data class |
| **No authentication** ([ADR 0001](adr/0001-shared-access-without-authentication.md)) | Out of scope for a local demo with fictional data; avoids identity, session, and role logic | Anyone can change any ticket's status; no "my tickets" view |
| **SQLite** | Zero-configuration local file; no server to install | Limited Unicode case folding in `lower()`; single-file, single-machine database; not intended for concurrent multi-user production load |
| **Enums stored as strings, no lookup tables** | Readable data, simple model, values fixed by the specification | Adding a category requires a code change |
| **Guides via `HasData`, demo tickets via a startup seeder** | Guides are fixed content tied to the schema; ticket timestamps must be relative to the current time | Two seeding mechanisms to understand |
| **Migrations applied automatically at startup** | The application works after `dotnet run` with no manual database step | Not appropriate for production deployments, where migrations are normally applied as a controlled step |
| **No concurrency token** | Keeps the schema and code simple | Two simultaneous status updates on the same ticket use last-save-wins (transition rules still apply per request) |
| **PageModel tests on in-memory SQLite instead of browser tests** | Fast, isolated, exercise real SQL translation | Rendered HTML, JavaScript validation, and layout are verified manually only |
