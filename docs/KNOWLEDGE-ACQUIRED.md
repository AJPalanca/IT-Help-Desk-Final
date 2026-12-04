# IT Help Desk — Technical Knowledge Demonstrated

This document records the technical knowledge demonstrated in building the IT Help Desk Ticket Management System. Each topic explains the concept, how it was applied in this application, why it was useful, and where the evidence is in the repository.

The content is based only on evidence in the repository: source code, automated tests, documentation, and Git history. It does not describe personal experiences or events that are not recorded there.

**Related documents:** [README](../README.md) · [ARCHITECTURE.md](ARCHITECTURE.md) · [SPEC.md](SPEC.md) · [TEST-REPORT.md](TEST-REPORT.md) · [CONTEXT.md](../CONTEXT.md)

---

## Contents

1. [ASP.NET Core Razor Pages and PageModels](#1-aspnet-core-razor-pages-and-pagemodels)
2. [Dependency injection](#2-dependency-injection)
3. [Entity Framework Core and SQLite](#3-entity-framework-core-and-sqlite)
4. [Database migrations and seed data](#4-database-migrations-and-seed-data)
5. [Domain modeling and business rules](#5-domain-modeling-and-business-rules)
6. [Server-side and client-side validation](#6-server-side-and-client-side-validation)
7. [Post-Redirect-Get pattern](#7-post-redirect-get-pattern)
8. [Bootstrap responsive design](#8-bootstrap-responsive-design)
9. [Automated unit and integration testing](#9-automated-unit-and-integration-testing)
10. [Database persistence testing](#10-database-persistence-testing)
11. [Regression testing and defect correction](#11-regression-testing-and-defect-correction)
12. [CRLF newline normalization](#12-crlf-newline-normalization)
13. [SQLite Unicode search limitations](#13-sqlite-unicode-search-limitations)
14. [Requirements traceability](#14-requirements-traceability)
15. [Git branching and incremental development](#15-git-branching-and-incremental-development)
16. [AI-assisted software development and human verification](#16-ai-assisted-software-development-and-human-verification)

---

## 1. ASP.NET Core Razor Pages and PageModels

**Concept.** Razor Pages is a page-focused ASP.NET Core framework. Each page has a Razor view (`.cshtml`) for markup and a PageModel class (`.cshtml.cs`) with handler methods such as `OnGetAsync` and `OnPostAsync`. Properties marked `[BindProperty]` receive form or query-string values through model binding, and handlers return results such as `Page()`, `RedirectToPage()`, or `NotFound()`.

**Application.**
- Six feature pages plus two error pages, each with its own PageModel: the dashboard, Submit Ticket, ticket list, ticket details, guide list, guide details, the status-code page, and the error page.
- Route templates with constraints: `@page "{id:int}"` on both details pages, and `@page "/StatusCode/{code:int}"`.
- `[BindProperty(SupportsGet = true, Name = "status")]` binds the ticket list filters from the query string. `[BindProperty]` on `Input` and `NewStatus` binds POSTed form data.
- Tag helpers (`asp-for`, `asp-page`, `asp-route-id`, `asp-validation-for`, `asp-items`) generate labels, links, validation markup, and dropdowns.
- A shared `_Layout.cshtml` provides the navigation bar and loads Bootstrap and jQuery.

**Why it was useful.** Each feature's markup and logic sit side by side, which suits a small application with a handful of forms. Antiforgery protection and model validation are built in.

**Evidence.** `ITHelpDesk/Pages/**`, especially `Pages/Tickets/Details.cshtml.cs` (GET and POST handlers, `NotFound()`, `RedirectToPage`) and `Pages/Tickets/Index.cshtml.cs` (query-string binding).

## 2. Dependency injection

**Concept.** Dependency injection (DI) lets the framework create objects and supply their dependencies, instead of classes constructing them. ASP.NET Core has a built-in DI container with service lifetimes (singleton, scoped, transient).

**Application.**
- `Program.cs` registers Razor Pages and the database context: `builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(...))`. `AddDbContext` registers the context as **scoped**, so each HTTP request gets its own instance.
- PageModels receive the context through C# primary constructors, for example `public class CreateModel(AppDbContext db) : PageModel`.
- At startup, `Program.cs` creates a scope with `app.Services.CreateScope()` to resolve a context for migration and seeding outside a request.
- The connection string is read from configuration (`appsettings.json`, `ConnectionStrings:DefaultConnection`), not hard-coded.

**Why it was useful.** Pages do not manage database connections. Because the dependency is a constructor parameter, tests can pass in a context connected to an in-memory database without any web server (see [§9](#9-automated-unit-and-integration-testing)).

**Evidence.** `ITHelpDesk/Program.cs`; constructors in every data-driven PageModel; test setup in `ITHelpDesk.Tests/*PageTests.cs`.

## 3. Entity Framework Core and SQLite

**Concept.** Entity Framework Core is an object-relational mapper. A `DbContext` exposes `DbSet<T>` collections, translates LINQ queries into SQL, and tracks entity changes so `SaveChanges` can write them. SQLite is a serverless, file-based relational database.

**Application.**
- `AppDbContext` exposes `Tickets` and `TroubleshootingGuides` and configures them with the Fluent API in `OnModelCreating`: keys, required columns, and maximum lengths taken from constants on the entities.
- Enums are stored as readable text with `HasConversion<string>()`.
- A `ValueConverter` marks timestamps as `DateTimeKind.Utc` when they are read, because SQLite does not store the kind.
- Queries are composed as `IQueryable` (filters are added conditionally) and run asynchronously (`ToListAsync`, `FirstOrDefaultAsync`, `AnyAsync`, `SaveChangesAsync`).
- Read-only queries use `AsNoTracking()`. The status update deliberately loads a **tracked** entity so `SaveChangesAsync` persists the change.
- The dashboard uses a server-side `GroupBy` with `Count()` to get all statistics in one query.

**Why it was useful.** All data access is strongly typed and parameterized, with no hand-written SQL. SQLite needs no installation, so the application runs with only the .NET SDK.

**Evidence.** `ITHelpDesk/Data/AppDbContext.cs`, `Pages/Index.cshtml.cs` (grouped query), `Pages/Tickets/Index.cshtml.cs` (composed query), `Pages/Tickets/Details.cshtml.cs` (tracked update).

## 4. Database migrations and seed data

**Concept.** EF Core migrations record schema changes as versioned C# classes that can be applied to any database. `HasData` adds fixed seed rows to a migration. Data that depends on runtime values can be seeded with application code instead.

**Application.**
- Two migrations: `20261203002450_InitialCreate` (Tickets) and `20261204000636_AddTroubleshootingGuides` (guides table plus six guides).
- `Program.cs` applies migrations at startup with `db.Database.Migrate()`, so a new machine needs no manual database setup.
- Guides are seeded with `HasData` and fixed IDs 1–6, so they are inserted exactly once.
- Demo tickets are seeded by `SeedData.SeedDemoTicketsAsync`, because their timestamps are relative to the current time. The seeder does nothing if any ticket already exists, so restarts never duplicate or overwrite data.
- Demo tickets are created through `Ticket.Create` and moved through `ChangeStatus`, so seed data obeys the same business rules as real data.
- Migrations are tracked in Git; database files are ignored.

**Why it was useful.** The schema history is reproducible, and the application works immediately after `dotnet run`. The tests apply the same migrations to their in-memory databases, so they test the real schema.

**Evidence.** `ITHelpDesk/Migrations/`, `ITHelpDesk/Data/SeedData.cs`, `ITHelpDesk/Data/GuideSeedData.cs`, `.gitignore`; tests in `SeedDataTests.cs` and `GuideSeedDataTests.cs` (including a test that applies `InitialCreate` first and then upgrades). Fresh-install verification in [TEST-REPORT.md §7](TEST-REPORT.md#7-fresh-installation-and-database-persistence-results).

## 5. Domain modeling and business rules

**Concept.** Domain modeling captures the language and rules of the problem area in code. A rich entity protects its own consistency: it exposes behavior (methods) instead of freely settable fields, so invalid states cannot be created.

**Application.**
- A glossary and domain model were written first in `CONTEXT.md` (Ticket, Requester, Technician, Category, Priority, Status, Transition, Active ticket), and the code uses the same names.
- `Ticket` has private setters and a private constructor. The only way to create one is `Ticket.Create(...)`, which sets `Status = Open` and `CreatedAt = UpdatedAt = utcNow`.
- The status lifecycle is a small state machine: a static dictionary defines allowed transitions; `GetAllowedTransitions` exposes them to the UI; `ChangeStatus` applies them, treats the same status as a no-op, and throws `InvalidOperationException` for anything else.
- Time is passed in as `utcNow` instead of read from the clock, which keeps the rules deterministic and testable.
- Length limits are constants on the entity and are reused by the database configuration and the input model.

**Why it was useful.** The rules hold no matter which page (or seeder, or tampered request) changes a ticket, and they can be unit tested without a database.

**Evidence.** `ITHelpDesk/Models/Ticket.cs`, `CONTEXT.md` (glossary and business rules), `docs/SPEC.md` §5 (BR-1 to BR-9), `ITHelpDesk.Tests/TicketTests.cs` (data-driven transition matrices and a structural test that system-set fields have no public setters).

## 6. Server-side and client-side validation

**Concept.** Server-side validation is the authoritative check, because any client can send any request. Client-side validation gives immediate feedback in the browser. In ASP.NET Core, data annotation attributes drive both: the server validates them during model binding, and tag helpers emit `data-val-*` attributes that jQuery Validation Unobtrusive reads.

**Application.**
- `TicketInputModel` uses `[Required]`, `[StringLength]`, and `[EmailAddress]` with user-friendly messages. `CreateModel.OnPostAsync` checks `ModelState.IsValid` before creating a ticket; on failure the page redisplays with input preserved.
- `Category` is a nullable enum with `[Required]` and no default, so the user must choose one. `Priority` defaults to `Medium`.
- The Create page includes `_ValidationScriptsPartial` (jQuery Validation and Unobtrusive) for client-side checks.
- The status update validates `NewStatus` (missing, unparseable, or undefined values) before calling the entity, and then relies on the entity for the transition rules.
- Filter pages ignore undefined enum values in the query string instead of failing.
- A separate input model prevents **overposting**: system-set fields cannot be bound from form data.

**Why it was useful.** Users get clear messages next to each field, while the server still rejects invalid or tampered input.

**Evidence.** `ITHelpDesk/Pages/Tickets/TicketInputModel.cs`, `Pages/Tickets/Create.cshtml(.cs)`, `Pages/Tickets/Details.cshtml.cs`, `ITHelpDesk.Tests/TicketInputModelTests.cs` (27 tests), and the HTTP overposting and antiforgery checks in [TEST-REPORT.md §4.2](TEST-REPORT.md#42-nonfunctional-requirements).

## 7. Post-Redirect-Get pattern

**Concept.** After a successful POST, the server responds with a redirect to a GET page instead of rendering HTML directly. Refreshing the resulting page repeats only the GET, so the form is not resubmitted. A one-time message can be carried across the redirect with `TempData`.

**Application.**
- A successful ticket submission saves the ticket, stores "Ticket #N submitted successfully. Keep this number to track your request." in `TempData`, and redirects to `/Tickets/Details/{id}`.
- A successful status update stores "Status updated to X." (or an informational message for a no-op) and redirects back to the same details page.
- Failed POSTs (validation errors, rejected transitions) render the page directly, so input and error messages are kept.

**Why it was useful.** It prevents duplicate tickets and repeated status changes when a user refreshes, and gives the new ticket a bookmarkable URL.

**Evidence.** `RedirectToPage("Details", ...)` and `TempData` in `Pages/Tickets/Create.cshtml.cs` and `Pages/Tickets/Details.cshtml.cs`; redirect assertions in `SubmitTicketPageTests.cs` and `TicketStatusUpdatePageTests.cs`.

## 8. Bootstrap responsive design

**Concept.** Bootstrap provides a mobile-first grid, responsive utilities, and ready-made components. Layouts adapt to screen width through breakpoint classes such as `col-md-6` and `row-cols-lg-5`.

**Application.**
- A collapsing navbar (`navbar-expand-sm` with a toggler button) and the viewport meta tag in `_Layout.cshtml`.
- Grid layouts that stack on small screens: dashboard cards (`row-cols-2 row-cols-md-3 row-cols-lg-5`), guide cards, and two-column form rows.
- `table-responsive` wrappers so tables scroll horizontally on narrow screens.
- Components: cards, badges, alerts, progress bars, breadcrumbs, and form controls. No charting library.
- Accessibility basics: labels on every input, `scope` on table headers, `aria-labelledby` sections, `role="status"` on result messages, progress bars with ARIA values, and badges that always show text, not only color. A custom focus outline for dashboard card links and a `prefers-reduced-motion` rule are in `site.css`.

**Why it was useful.** The application is usable on desktop and mobile without custom layout code.

**Evidence.** `ITHelpDesk/Pages/Shared/_Layout.cshtml`, `Pages/Index.cshtml`, `Pages/Tickets/Index.cshtml`, `wwwroot/css/site.css`. Desktop and 390 px mobile layout were checked manually by the developer ([TEST-REPORT.md §11](TEST-REPORT.md#11-manual-acceptance-testing-checklist)).

## 9. Automated unit and integration testing

**Concept.** Unit tests check small pieces of logic in isolation. Integration tests check that components work together, here a PageModel, EF Core, and a real SQLite database. MSTest provides `[TestClass]`, `[TestMethod]`, data-driven `[DataRow]` tests, and setup and cleanup hooks.

**Application.**
- **Unit tests (no database):** `TicketTests` (creation defaults, every valid and invalid transition, same-status no-op, `GetAllowedTransitions` for every status), `TicketInputModelTests` (validation rules), `TicketDisplayTests` (display names and badge classes), and seed-data content checks.
- **PageModel integration tests:** each test opens an in-memory SQLite connection (`Data Source=:memory:`), applies the real migrations, constructs the PageModel with the `AppDbContext`, calls its handler, and asserts on the result and the stored data. These cover submission, the ticket list (ordering, search, filters, combinations, wildcard characters, accented text), status updates (allowed, same-status, invalid, tampered, closed, unknown id), guides, and dashboard statistics.
- Tests run in parallel at method level; each test uses its own database.
- **Final result: 184 tests, 184 passed, 0 failed, 0 skipped.**

**Why it was useful.** Real SQLite exercises the same SQL translation and case-sensitivity behavior as the running application, which is how the accented-search defect was reproduced in a test. The suite runs in seconds with `dotnet test`.

**Evidence.** `ITHelpDesk.Tests/` (10 test classes), `MSTestSettings.cs`; test counts by class in [TEST-REPORT.md §5](TEST-REPORT.md#5-automated-testing-results).

## 10. Database persistence testing

**Concept.** Persistence testing checks that data written by the application survives being read back by a new context or a restarted application, and that startup routines are idempotent.

**Application.**
- `SubmitTicketPageTests.SubmittedTicket_PersistsAcrossRestart_WithFileDatabase` uses a uniquely named temporary database **file**, submits a ticket, then opens a new context, re-runs migrations and seeding (simulating a restart), and confirms the ticket is still there.
- `TicketStatusUpdatePageTests.StatusChange_PersistsAcrossRestart_WithFileDatabase` uses the same technique to check that a status change persists across a restart and appears in the ticket list filters.
- `SeedDataTests` checks that seeding an empty database inserts 12 tickets, that running it again inserts nothing, and that a database containing any non-demo ticket is left unchanged.
- `GuideSeedDataTests` checks that the guides are seeded exactly once by the migrations, including when upgrading a database that only has `InitialCreate`.
- `AppDbContext`'s UTC converter is verified by asserting `DateTimeKind.Utc` on values read back.
- Outside the automated suite, a fresh installation was started and restarted twice on an isolated clone to confirm no duplicate seed data.

**Why it was useful.** In-memory tests alone cannot show that data survives a restart. These tests protect requirements FR-2, FR-8, and BR-9.

**Evidence.** The test files above; [TEST-REPORT.md §7](TEST-REPORT.md#7-fresh-installation-and-database-persistence-results).

## 11. Regression testing and defect correction

**Concept.** Regression testing re-checks existing behavior after changes. A reliable defect fix follows the sequence: reproduce the defect, find the root cause, make a minimal fix, and add a test that fails before the fix and passes after it.

**Application.**
- A final regression pass checked every requirement against a fresh clone of the application, with the working database left untouched (its SHA-256 hash was compared before and after).
- Three defects were found and corrected:
  - **D-1:** multiline descriptions accepted by the browser were rejected by the server (see [§12](#12-crlf-newline-normalization)).
  - **D-2:** searches with an accented capital letter typed exactly as stored found nothing (see [§13](#13-sqlite-unicode-search-limitations)).
  - **D-3:** the error page shown outside the Development environment was the template's developer-oriented page; it was replaced with a friendly page.
- 21 new test cases were added. They were also run against the unfixed source, where 5 failed, which shows that they detect the defects.
- No existing tests were removed or weakened. The suite grew from 163 to 184 tests.

**Why it was useful.** Each fix is proven by a test and protected against reappearing.

**Evidence.** [TEST-REPORT.md §5.1 and §9](TEST-REPORT.md#9-defects-identified-and-corrected); commit `4e23011`.

## 12. CRLF newline normalization

**Concept.** Line endings differ between systems and protocols: LF (`\n`) and CRLF (`\r\n`). Under the HTML form-submission rules, browsers send every line break in a `<textarea>` as CRLF (2 characters), but the client-side length check counts each line break as 1 character.

**Application.**
- The defect (D-1): a 2,000-character description with 9 line breaks passed the browser's check but arrived at the server as 2,009 characters and was rejected.
- The fix: the `TicketInputModel.Description` setter replaces `\r\n` with `\n` during model binding, **before** validation. The server now counts the same way as the browser, the 2,000-character limit is unchanged, and descriptions are stored with `\n`, matching the seed data.
- Boundary tests check exactly 2,000 characters (accepted) and 2,001 characters (rejected) with several numbers of line breaks.

**Why it was useful.** It removed a mismatch between client and server rules that affected every browser and operating system, without weakening the limit.

**Evidence.** `ITHelpDesk/Pages/Tickets/TicketInputModel.cs` (the `Description` setter and its comment); `TicketInputModelTests.cs` (`Description_CrlfLineBreaks_AreNormalizedToLf` and the boundary tests); `SubmitTicketPageTests.ValidSubmission_CrlfDescriptionAtBrowserLimit_IsSavedWithLfLineBreaks`; [TEST-REPORT.md §9](TEST-REPORT.md#9-defects-identified-and-corrected).

## 13. SQLite Unicode search limitations

**Concept.** Case-insensitive comparison requires case folding. .NET's `ToLowerInvariant()` folds all Unicode letters, but SQLite's built-in `lower()` folds only ASCII `A`–`Z`. Full Unicode case-insensitivity in SQLite needs an extension such as ICU, or a separately stored normalized column.

**Application.**
- The defect (D-2): the search term was lower-cased in .NET (`É` → `é`), but the column was lower-cased by SQLite (`É` stays `É`), so `Élodie` could not find "Élodie".
- The fix: the ticket list also compares the term folded the same way SQLite folds it (ASCII letters only). This matches a superset of the previous results, so nothing that matched before stops matching.
- The remaining limitation is documented: a lower-case accented letter does not match a stored capital (`élodie` does not find "Élodie"). Full Unicode support was left out of scope.

**Why it was useful.** It fixed the most likely case (typing a name as written) with a small change and no schema migration, and clearly documented what is still not supported.

**Evidence.** `ITHelpDesk/Pages/Tickets/Index.cshtml.cs` (search comment and `asciiFoldedTerm`); `TicketListPageTests.Search_NonAsciiText_MatchesWhenTypedAsStored`; [TEST-REPORT.md §10](TEST-REPORT.md#10-known-limitations).

## 14. Requirements traceability

**Concept.** Requirements traceability links each requirement to the code that implements it and the evidence that verifies it, so it is clear that nothing has been missed or left unverified.

**Application.**
- `docs/SPEC.md` gives every requirement an identifier: functional requirements FR-1 to FR-9, nonfunctional requirements NFR-1 to NFR-12, business rules BR-1 to BR-9, and acceptance criteria AC-1 to AC-8, plus stretch features S-1 and S-2.
- `docs/TEST-REPORT.md` §4 contains a traceability matrix listing, for each identifier, the implementing files, the verification methods (unit, PageModel, HTTP, database inspection, code review, manual browser), the specific test classes, and the result.
- Results distinguish what was verified automatically, what was confirmed manually by the developer, and what remains *Pending Manual Verification*.

**Why it was useful.** It shows which requirements are verified and how, and makes gaps explicit instead of hidden.

**Evidence.** [SPEC.md](SPEC.md); [TEST-REPORT.md §4](TEST-REPORT.md#4-requirements-traceability-matrix).

## 15. Git branching and incremental development

**Concept.** Feature branching develops each unit of work on its own branch and merges it into the main branch through a pull request, keeping `main` stable and the history easy to follow.

**Application.** The Git history shows one branch and one pull request per issue, merged in order:

| Pull request | Branch | Work |
|---|---|---|
| #11 | `issue-1-project-setup` | Initialized the Razor Pages application |
| #12 | `issue-2-requirements-design` | Requirements analysis and system design documentation |
| #13 | `issue-3-ticket-model-database` | Ticket model, SQLite database, and automated tests |
| #14 | `issue-4-submit-tickets` | Ticket submission form, validation, and confirmation |
| #15 | `issue-5-view-track-tickets` | Ticket listing, search, filtering, and details |
| #16 | `issue-6-update-ticket-status` | Status updates and lifecycle validation |
| #17 | `issue-7-troubleshooting-knowledge-base` | Troubleshooting guides |
| #18 | `issue-8-help-desk-dashboard` | Dashboard (stretch S-1) |
| #19 | `issue-9-test-review-application` | Regression testing, defect fixes, test report |
| — | `issue-10-system-documentation` | System documentation (this branch) |

Design came before code (specification and ADRs in #12), core features followed in dependency order, the stretch feature was built only after the core was complete (as the specification requires), and testing and documentation came last. Migrations were added incrementally (the guides table arrived with #17 as a second migration rather than by editing the first).

**Why it was useful.** Each change is small and reviewable, and the history documents the order in which the system was built.

**Evidence.** `git log` (commits `5e435fa` through `d787da5`); `ITHelpDesk/Migrations/`.

## 16. AI-assisted software development and human verification

**Concept.** AI coding assistants can draft code, tests, and documentation, but their output must be verified. Good practice is to give the assistant clear written context, keep changes small, require evidence for claims, and have a human independently check the results that matter.

**Application.** The repository records how this was done:

- **Written context for the assistant.** `CONTEXT.md` (glossary, rules, and scope), `docs/SPEC.md`, and the ADRs define the domain, constraints, and decisions explicitly, including what is out of scope.
- **Recorded division of work.** `TEST-REPORT.md` states which evidence was produced by Claude (the AI assistant): unit, PageModel, and HTTP tests, database inspection, and code review. It separately states which checks were performed by the developer: manual browser acceptance testing and an independent `dotnet build` / `dotnet test` run.
- **Isolation of AI testing.** Claude's runtime testing used a fresh clone with its own database on separate ports, and the working database was verified unchanged by comparing its hash.
- **Independent human verification.** The developer's own `dotnet build` and `dotnet test` run produced the same result as Claude's (184 of 184 passing). Browser-only behavior is marked *(developer-confirmed)*, and items the developer did not report are left as *Pending Manual Verification* rather than claimed as passed.
- **Evidence-based defect fixes.** Each defect was reproduced before it was fixed, and the regression tests were shown to fail on the unfixed source.

**Why it was useful.** It keeps claims about the system honest and traceable, and makes clear which conclusions rest on automated evidence and which on human observation.

**Evidence.** [TEST-REPORT.md §3, §5, §11, and §12](TEST-REPORT.md#3-testing-methodology); [CONTEXT.md](../CONTEXT.md); [SPEC.md](SPEC.md).
