# IT Help Desk Ticket Management System — Test Report

**Date:** 2026-12-03
**Scope:** Final quality assurance and regression testing of the core requirements and stretch feature S-1 (Dashboard)
**Baseline:** branch `issue-9-test-review-application` at commit `3b6190a`, with 163 passing automated tests
**Testers:** automated tests, HTTP verification, database inspection, and code review by Claude (AI assistant). Manual browser acceptance testing and an independent `dotnet build` / `dotnet test` run by the developer.
**Related documents:** [SPEC.md](SPEC.md) · [CONTEXT.md](../CONTEXT.md) · [ADR 0001](adr/0001-shared-access-without-authentication.md) · [ADR 0002](adr/0002-direct-dbcontext-in-pagemodels.md)

---

## 1. Testing objectives

1. Check every functional requirement (FR), nonfunctional requirement (NFR), business rule (BR), and acceptance criterion (AC) in SPEC.md against the implementation, and record the evidence.
2. Regression-test ticket submission, the ticket list, ticket details, status updates, troubleshooting guides, the dashboard, seeding, and persistence.
3. Investigate the known CRLF character-count discrepancy and the local HTTPS redirection warning.
4. Verify a fresh installation on a new database without touching the working `helpdesk.db`.
5. Review code quality and baseline security for a local prototype that uses fictional data.
6. Fix confirmed defects with minimal changes and add regression tests, without adding features or changing the architecture.

## 2. Test environment and technology stack

| Item | Value |
|---|---|
| OS | Windows 11 Home 10.0.22631 |
| .NET SDK / ASP.NET Core runtime | 10.0.403 / 10.0.14 |
| Framework | ASP.NET Core Razor Pages (`net10.0`, nullable enabled) |
| Data access | EF Core 10.0.15 with `Microsoft.EntityFrameworkCore.Sqlite`, and the `dotnet-ef` 10.0.15 local tool |
| Database | SQLite (`Data Source=helpdesk.db`) |
| Tests | MSTest 4.0.2 (`ITHelpDesk.Tests`) |
| UI libraries | Bootstrap 5.3.3, jQuery 3.7.1, jQuery Validation with unobtrusive validation (bundled with the template) |
| HTTP verification | Ad hoc Python 3.12 scripts (standard library only) and curl, run against an isolated copy. They are not part of the repository, as CONTEXT.md specifies. |

## 3. Testing methodology

| Method | Abbrev. | What it means in this report |
|---|---|---|
| Unit test | **UT** | MSTest, pure C#, no database |
| PageModel / query test | **PM** | MSTest. A PageModel is built directly with an `AppDbContext` on an in-memory SQLite database (or a temporary file) with migrations applied. Results and data are checked, not rendered HTML. |
| HTTP verification | **HTTP** | Real HTTP requests to the running application (Kestrel), with cookies and antiforgery tokens, checking status codes, redirects, and the **rendered HTML markup**. JavaScript is not executed and nothing is rendered visually. |
| Database inspection | **DB** | A read-only (`mode=ro`) SQLite inspection of the **isolated copy's** database |
| Code review | **CR** | Reading the source code against the specification |
| Developer manual browser test | **MAN** | Visual and interactive checks in a real browser, **performed and reported by the developer**. Claude did not perform or observe these checks; results are recorded as the developer confirmed them (see §11). Items the developer did not report remain *Pending Manual Verification*. |

**Who did what.** UT, PM, HTTP, DB, and CR evidence was produced by Claude. MAN evidence comes only from the developer's confirmation. The developer also ran `dotnet build` and `dotnet test` independently (see §5). Results that rely on MAN evidence are marked **(developer-confirmed)** in the tables below.

**Isolation.** All of Claude's runtime testing used a fresh `git clone` of the committed repository in a temporary folder, run on separate ports (5199, plus 5035/7240 for the `https` profile check), with its own `helpdesk.db`. The working `ITHelpDesk/helpdesk.db` was never opened, modified, or deleted. Its SHA-256 (`2a19bbd8…a07a11605b`) was identical before and after testing, and no `-wal` or `-shm` files were created next to it.

**Defect confirmation.** Each defect was reproduced against the unfixed build before it was corrected. The new regression tests were also run against the unfixed source, and they failed there (see §9).

---

## 4. Requirements traceability matrix

Result key: **Pass** = verified by the listed method(s). **Pass (fixed)** = a defect was found, corrected, and re-verified. **(developer-confirmed)** = the browser-dependent part was confirmed by the developer's manual testing (MAN), not by Claude. **Pending Manual Verification** = it needs a person with a browser and was not covered by the developer's reported checks.

Test file abbreviations: `TT` TicketTests · `TIM` TicketInputModelTests · `TD` TicketDisplayTests · `SD` SeedDataTests · `GSD` GuideSeedDataTests · `ST` SubmitTicketPageTests · `TL` TicketListPageTests · `TSU` TicketStatusUpdatePageTests · `GP` GuidePageTests · `DB` DashboardPageTests (all in `ITHelpDesk.Tests/`).

### 4.1 Functional requirements

| ID | Requirement | Implementation | Verification | Result |
|---|---|---|---|---|
| FR-1 | Submit a ticket through a validated form | `Pages/Tickets/Create.cshtml(.cs)`, `TicketInputModel.cs` | UT (`TIM`), PM (`ST`), HTTP (valid, invalid, over-length, bad email, undefined and unparseable enums, CRLF boundary), MAN (submission, client-side validation, 2,000-character multiline description) | **Pass (fixed)**: see D-1. Browser behavior developer-confirmed. |
| FR-2 | Tickets stored persistently in SQLite via EF Core | `Data/AppDbContext.cs`, `Program.cs` | PM (`ST.SubmittedTicket_PersistsAcrossRestart_WithFileDatabase`, new), HTTP and DB across a real application restart, MAN (persistence across restarts) | Pass (developer-confirmed in the browser as well) |
| FR-3 | List all tickets, newest first | `Pages/Tickets/Index.cshtml(.cs)` | PM (`TL.NoFilters…`, `TL.NewlySubmittedTicket_AppearsFirst`), HTTP (#1–#12 in order; a new ticket is listed first), MAN (ordering) | Pass (developer-confirmed in the browser as well) |
| FR-4 | Filter by Status and Category, search title and requester name, in any combination | `Pages/Tickets/Index.cshtml.cs` | PM (`TL`: search, Status and Category filters, combinations, wildcards, accented text), HTTP (8 filter and search combinations, undefined values, blank search), MAN (searching, filtering, `Élodie` and `Écran`) | **Pass (fixed)**: see D-2. Developer-confirmed in the browser. Unicode case limitation documented in §10. |
| FR-5 | View full ticket details | `Pages/Tickets/Details.cshtml(.cs)` | PM (`ST`, `TSU`), HTTP (all 10 field labels, pre-line description, Back link), MAN (ticket details) | Pass (developer-confirmed in the browser as well) |
| FR-6 | Update status within allowed transitions | `Models/Ticket.cs`, `Details.cshtml.cs` | UT (`TT`), PM (`TSU`), HTTP (every allowed transition, including reopen, plus tampered, unparseable, empty, Closed, and unknown-id POSTs), MAN (valid transitions, reopening, closing) | Pass (developer-confirmed in the browser as well) |
| FR-7 | Browse guides, filter by category, read individual guides | `Pages/Guides/*`, `Data/GuideSeedData.cs` | PM (`GP`), UT (`GSD`), HTTP (list order, Hardware filter, empty Other filter, undefined filter, all 6 detail pages), MAN (all 6 guides, category filtering) | Pass (developer-confirmed in the browser as well) |
| FR-8 | Seed 6 guides and 12 demo tickets on first run, with no duplication or overwriting | `GuideSeedData.cs` (HasData), `SeedData.cs`, `Program.cs` | UT (`SD`), PM (`GSD`, `SD`: 2 new database tests), fresh install with 2 restarts (DB, log) | Pass |
| FR-9 | Home page with navigation to all core features | `Pages/Index.cshtml`, `Shared/_Layout.cshtml` | HTTP (navbar links, quick actions, card links, `/Privacy` returns 404), MAN (navigation, desktop and 390 px mobile) | Pass (developer-confirmed) |

### 4.2 Nonfunctional requirements

| ID | Requirement | Implementation | Verification | Result |
|---|---|---|---|---|
| NFR-1 | No service, repository, or Unit of Work layers | PageModels inject `AppDbContext` | CR | Pass |
| NFR-2 | Clean, consistent Bootstrap UI. Validation messages next to fields. | All pages | HTTP (a `asp-validation-for` span follows each field; server error text rendered), CR, MAN (client-side validation, readability, desktop and mobile layout) | Pass (developer-confirmed) |
| NFR-3 | Usable at desktop and mobile widths | Bootstrap grid, `table-responsive`, navbar toggler, viewport meta tag | HTTP (markup present), CR, MAN (desktop and 390 px mobile width) | Pass (developer-confirmed). Claude performed no viewport testing. |
| NFR-4 | Labels on inputs, badges with text, semantic headings | All forms and badges | HTTP (`for=` labels on all 6 Create inputs, badge text present), CR (h1 per page, h2 sections), MAN (keyboard navigation, visible focus, readability) | Pass (markup; keyboard and focus developer-confirmed). Assistive technology (screen readers) was not tested. |
| NFR-5 | Antiforgery, separate input model, HTML encoding, no raw HTML | Razor defaults, `TicketInputModel` | HTTP (POST without a token returns **400** on both forms; overposted `Id`/`Status`/`CreatedAt` ignored; `<script>` and `<b>` rendered encoded), UT (new structural tests), CR (no `Html.Raw` anywhere) | Pass |
| NFR-6 | Friendly messages, never unhandled exceptions. 404 for a missing ticket or guide. | `Details.cshtml.cs`, `StatusCode.cshtml`, `Error.cshtml` | PM, HTTP (5 unknown URLs return the friendly 404; an unknown-id status POST returns the friendly 404; the Error page was checked in Production), MAN (friendly 404 pages, improved error page) | **Pass (fixed)**: see D-3. Developer-confirmed in the browser. |
| NFR-7 | Business rules enforced in `Ticket` | `Models/Ticket.cs` | UT (`TT`: transition matrix; new private-setter test) | Pass |
| NFR-8 | Stored in UTC, displayed in server local time | `AppDbContext` UTC converter, `TicketDisplay.FormatDate` | PM (`DateTimeKind.Utc` asserted), DB (stored values are UTC), CR (`ToLocalTime()` with `MMM d, yyyy h:mm tt`), MAN (timestamps shown after submission) | Pass (storage; timestamps displayed, developer-confirmed). The exact display format and local-time conversion were not separately reported: **Pending Manual Verification** |
| NFR-9 | All seed data fictional | `SeedData.cs`, `GuideSeedData.cs` | UT (`@example.com`), DB (0 non-example emails), CR | Pass |
| NFR-10 | Runs locally with `dotnet run`; the database is created and migrated at startup | `Program.cs` | Fresh install: `dotnet restore`, `dotnet build`, and `dotnet run` with no database present | Pass |
| NFR-11 | Database files excluded from Git, migrations tracked | `.gitignore` | `git check-ignore` (`*.db`, `*.db-journal`, `*.db-wal`, `*.db-shm`, `bin/`, `obj/`, `TestResults/`), `git ls-files` (5 migration files tracked) | Pass |
| NFR-12 | DI, async EF Core, nullable types, glossary naming | All code | CR, build with 0 warnings | Pass |

### 4.3 Business rules

| ID | Rule | Implementation | Verification | Result |
|---|---|---|---|---|
| BR-1 | Tickets are created only through `Ticket.Create` | `Ticket.cs` (private constructor), `Create.cshtml.cs`, `SeedData.cs` | CR, UT | Pass |
| BR-2 | New ticket: Open, `CreatedAt == UpdatedAt` (UTC) | `Ticket.Create` | UT, PM, HTTP, DB | Pass |
| BR-3 | `Id`, `Status`, `CreatedAt`, `UpdatedAt` not settable from form input | `TicketInputModel`, private setters on `Ticket` | UT (2 new structural tests), HTTP (overposting attempt ignored) | Pass |
| BR-4 | `GetAllowedTransitions` returns exactly §5.2 | `Ticket.cs` | UT (4 statuses), PM, HTTP (dropdown options for Open, Resolved, and Closed tickets) | Pass |
| BR-5 | Allowed transition sets `Status` and `UpdatedAt` | `Ticket.ChangeStatus` | UT, PM, DB (`UpdatedAt` changed after HTTP updates) | Pass |
| BR-6 | Same status is a no-op and does not change `UpdatedAt` | `Ticket.ChangeStatus`, `Details.cshtml.cs` | UT (4 statuses), PM (4 tickets), HTTP (info message, no save) | Pass |
| BR-7 | Any other transition throws and leaves the ticket unchanged | `Ticket.ChangeStatus` | UT (8 invalid pairs), PM, HTTP (In Progress → Closed; Closed → Open and Closed → Resolved) | Pass |
| BR-8 | UI offers only allowed transitions; a rejection is shown as a validation message | `Details.cshtml(.cs)` | PM, HTTP | Pass |
| BR-9 | The seeder does nothing when any tickets exist | `SeedData.SeedDemoTicketsAsync` | PM (`SD.SeedDemoTickets_WhenAnyTicketExists…`, new), fresh-install restarts (0 ticket INSERTs logged) | Pass |

### 4.4 Acceptance criteria

| ID | Criterion | Verification | Result |
|---|---|---|---|
| AC-1.1 | Valid submit creates an Open ticket with `CreatedAt == UpdatedAt`, then redirects with the success message | PM, HTTP (302 to `/Tickets/Details/13`, then the message), MAN (confirmation, ID, status, timestamps) | Pass (developer-confirmed in the browser as well) |
| AC-1.2 | Invalid input redisplays with preserved input and per-field messages; no ticket created | UT, PM, HTTP, MAN (client-side validation) | Pass (client-side validation developer-confirmed) |
| AC-1.3 | Priority defaults to Medium; Category has no default | UT, HTTP (rendered `selected` options) | Pass |
| AC-1.4 | Posting `Status`/`CreatedAt`/`UpdatedAt`/`Id` has no effect | UT, HTTP | Pass |
| AC-1.5 | Form links to the guides | HTTP | Pass |
| AC-1.6 | Ticket persists after restart | PM (new), HTTP and DB (real restart), MAN | Pass (developer-confirmed in the browser as well) |
| AC-2.1 | All tickets newest first, 7 columns, colored badges | PM, HTTP (columns, badge classes), MAN (ordering, readability) | Pass. Ordering and readability developer-confirmed. Badge colors were not separately reported: **Pending Manual Verification** |
| AC-2.2 | Filters and search individually and combined | PM, HTTP, MAN (searching, filtering) | Pass (fixed, D-2; developer-confirmed in the browser as well) |
| AC-2.3 | Filters in the URL; reloading or bookmarking reproduces results | HTTP (GET with query string; dropdowns keep their selection) | Pass |
| AC-2.4 | Clear Filters returns the unfiltered list | HTTP (link to `/Tickets`) | Pass |
| AC-2.5 | Helpful message when nothing matches | PM, HTTP | Pass |
| AC-2.6 | Each row links to the correct details page | HTTP | Pass |
| AC-3.1 | All 10 fields displayed; line breaks preserved | HTTP (labels, `white-space: pre-line`), MAN (ticket details) | Pass (details developer-confirmed). Visual line-break rendering was not separately reported: **Pending Manual Verification** |
| AC-3.2 | Back to Tickets link | HTTP | Pass |
| AC-3.3 | Nonexistent id returns the friendly 404 | PM, HTTP (`/999`, `/abc`), MAN | Pass (developer-confirmed in the browser as well) |
| AC-4.1 | Dropdown lists only allowed transitions | PM, HTTP | Pass |
| AC-4.2 | Valid transition updates status and `UpdatedAt`, with a success message | PM, HTTP, DB, MAN (valid transitions, reopening, closing) | Pass (developer-confirmed in the browser as well) |
| AC-4.3 | Tampered invalid transition shows a message; ticket unchanged | PM, HTTP, DB | Pass |
| AC-4.4 | Closed: form hidden, closed message | PM, HTTP | Pass |
| AC-5.1 | 6 guides listed with title, category, and summary | PM, HTTP, MAN | Pass (developer-confirmed in the browser as well) |
| AC-5.2 | Category filter works and can be cleared | PM, HTTP, MAN (category filtering) | Pass (developer-confirmed in the browser as well) |
| AC-5.3 | Detail shows formatted plain-text steps | HTTP (encoded content, pre-line), MAN (all 6 guides, readability) | Pass (developer-confirmed) |
| AC-5.4 | Nonexistent guide returns 404 | PM, HTTP, MAN (friendly 404 pages) | Pass (developer-confirmed in the browser as well) |
| AC-5.5 | No create, edit, or delete UI for guides | HTTP, CR (no such pages or handlers) | Pass |
| AC-6.1 | First run creates the database with 6 guides and 12 tickets covering every category, priority, and status | Fresh install, DB | Pass |
| AC-6.2 | Restart does not duplicate or modify data | Fresh install (2 restarts), PM | Pass |
| AC-6.3 | Seed data fictional | UT, DB, CR | Pass |
| AC-7.1 | Navbar has Home, Submit Ticket, Tickets, and Troubleshooting Guides; Privacy removed | HTTP | Pass |
| AC-7.2 | Home links to all core features | HTTP | Pass |
| AC-8.1 | `dotnet build` succeeds | Build: 0 warnings, 0 errors (Claude); build succeeded (developer's independent run) | Pass |
| AC-8.2 | `dotnet test` passes | 184/184 (Claude); 184/184 (developer's independent run) | Pass |
| AC-8.3 | Database files untracked; migrations tracked | git | Pass |

### 4.5 Stretch feature S-1 (Dashboard)

| Item | Verification | Result |
|---|---|---|
| Five count cards linking to `/Tickets?status=…` | PM (`DB`), HTTP (counts 12/3/3/3/3; links; each card count equals the number of tickets on its linked list), MAN (statistics, summary cards, navigation) | Pass (developer-confirmed in the browser as well) |
| Active counts by Category and Priority, including zero rows, excluding Closed | PM (`DB`), HTTP (`(9 active)`, Account/Access row) | Pass |
| Five most recent tickets, newest first, linked | PM, HTTP (#1–#5, then #13 first after a submission), MAN (recent tickets) | Pass (developer-confirmed in the browser as well) |
| Quick actions | HTTP | Pass |
| Live statistics after a submission and after status changes | PM, HTTP (13 total / 4 Open after submitting; 4 Closed / 3 Open after closing) | Pass |
| Empty state | PM | Pass. Rendered: Pending Manual Verification |
| S-2 Guide recommendations | Not implemented (by design, per SPEC §10) | Not applicable |

---

## 5. Automated testing results

| Run | Build | Passed | Failed | Skipped | Total |
|---|---|---|---|---|---|
| Baseline (before changes) | Succeeded, 0 warnings | 163 | 0 | 0 | 163 |
| **Final (after changes)** | **Succeeded, 0 warnings, 0 errors** | **184** | **0** | **0** | **184** |
| New tests run against the **unfixed** source (temporary clone) | Succeeded | 174 | 5 | 0 | 179 |
| **Independent run by the developer** (`dotnet build`, `dotnet test`) | **Succeeded** | **184** | **0** | **0** | **184** |

The first three runs were performed by Claude. The unfixed-source run is described in §9. It ran before the D-2 search test was added, so its total is 179. The last run was performed independently by the developer on their machine, and its results match Claude's final run.

Tests by class (final run): TicketTests 24 · TicketInputModelTests 27 · TicketDisplayTests 12 · SeedDataTests 5 · GuideSeedDataTests 6 · SubmitTicketPageTests 9 · TicketListPageTests 28 · TicketStatusUpdatePageTests 28 · GuidePageTests 17 · DashboardPageTests 28.

### 5.1 New automated tests (21 test cases)

| File | Test | Purpose |
|---|---|---|
| `TicketInputModelTests` | `Description_CrlfLineBreaks_AreNormalizedToLf` | D-1 regression |
| | `Description_AtMaxLengthAsCountedByBrowser_WithCrlfLineBreaks_IsValid` (1, 9, 500 line breaks) | D-1 boundary: exactly 2,000 by the browser's count is accepted |
| | `Description_OneOverMaxLengthAsCountedByBrowser_WithCrlfLineBreaks_IsInvalid` (0, 1, 9, 500) | D-1 boundary: 2,001 is still rejected, so the limit is not weakened |
| | `Description_OnlyLineBreaks_IsInvalid` | A description of only line breaks is still required to have text |
| | `Description_Null_AsBoundFromAnEmptyField_IsInvalid` | The setter's null handling keeps `[Required]` working |
| | `InputModel_ExposesOnlyRequesterEnteredFields` | BR-3 / overposting surface |
| `TicketTests` | `SystemSetFields_CannotBeSetFromOutsideTheEntity` | BR-3 |
| `SubmitTicketPageTests` | `ValidSubmission_CrlfDescriptionAtBrowserLimit_IsSavedWithLfLineBreaks` | D-1 end to end through the PageModel |
| | `SubmittedTicket_PersistsAcrossRestart_WithFileDatabase` | AC-1.6 (gap: only status changes had a restart test) |
| `SeedDataTests` | `SeedDemoTickets_EmptyDatabase_InsertsTwelve_AndRunningAgainDoesNotDuplicate` | FR-8 / BR-9 |
| | `SeedDemoTickets_WhenAnyTicketExists_InsertsNothingAndLeavesItUnchanged` | BR-9 (gap: never tested with a non-demo ticket) |
| `TicketListPageTests` | `Search_NonAsciiText_MatchesWhenTypedAsStored` (5 cases) | D-2 regression. Also confirms the previous `JOSÉ`/`josé` behavior did not regress. |

No existing tests were removed or changed, and no assertions were weakened.

---

## 6. Functional regression testing results

### 6.1 HTTP verification against the running application

These checks ran against the isolated fresh clone (Development environment, `http` profile). They check status codes, redirects, and rendered markup. They do not execute JavaScript or check visual appearance.

| Pass | Build | Result |
|---|---|---|
| Main functional pass | Original (unfixed) | 161/165 at first. The 4 failures were bugs in the test script (tag-helper attribute order; a token-less POST to a Closed ticket, which has no form). After fixing the script, all 4 were rechecked and pass. |
| CRLF boundary | Original (unfixed) | **1/2: defect D-1 reproduced** |
| Main functional pass | Corrected, new empty database | **165/165** |
| Restart persistence | Corrected, after a real restart | **8/8** |
| CRLF boundary | Corrected | **3/3** |
| Accented-capital search | Original, then corrected | `Élodie`/`Écran` not found before the fix; found after it |

The main pass covered: navbar and Privacy removal; dashboard heading, quick actions, card counts and links, recent tickets, and active summaries; card count compared with the filtered list for every status; list columns, badges, 8 search and filter combinations, the empty state, Clear Filters, and filter persistence; all 10 detail fields, the Back link, and dropdown contents for Open, Resolved, and Closed tickets; 5 unknown URLs returning the friendly 404; antiforgery 400s; Create form labels, the guides link, and Priority and Category defaults; invalid submissions with every message and preserved input; over-length, undefined, and unparseable values; a valid submission with PRG and the success message; overposting and HTML encoding; dashboard updates; the full status lifecycle including reopen, same-status, tampered, unparseable, empty, Closed, and unknown-id cases; and all six guides with filters and details.

### 6.2 Regression checklist (requested areas)

MAN = developer-confirmed manual browser testing (§11). All other evidence was produced by Claude.

| Area | Evidence | Result |
|---|---|---|
| Ticket submission and input validation | UT, PM, HTTP, MAN (including client-side validation) | Pass (after D-1 fix) |
| Automatic IDs, initial status, UTC timestamps | PM, HTTP, DB, MAN (confirmation, ID, status, timestamps) | Pass |
| Persistence across restarts | PM, HTTP and DB across a real restart, MAN | Pass |
| Listing, ordering, searching, combined filters | PM, HTTP, MAN (searching, filtering, ordering) | Pass (after D-2 fix) |
| Ticket details and nonexistent ticket | PM, HTTP, MAN (details, friendly 404) | Pass |
| Valid and invalid transitions | UT, PM, HTTP; MAN (valid transitions only) | Pass |
| Reopening resolved tickets | UT, PM, HTTP, MAN | Pass |
| Closed tickets cannot change status | UT, PM, HTTP | Pass |
| Same-status updates do not modify timestamps | UT, PM, HTTP | Pass |
| Guide listing, filtering, details | PM, HTTP, MAN (all six guides, category filtering) | Pass |
| All six guides seeded correctly | UT, PM, DB | Pass |
| Dashboard counts, summaries, recent tickets, navigation | PM, HTTP, MAN | Pass |
| Dashboard updates after submissions and status changes | PM, HTTP | Pass |
| Existing records not overwritten or duplicated | PM, fresh-install restarts | Pass |

---

## 7. Fresh installation and database persistence results

Performed in a temporary `git clone` of commit `3b6190a` (no database and no `bin`/`obj` folders), then repeated with the corrected source on a new empty database.

| Check | Command / evidence | Result |
|---|---|---|
| Dependencies restore | `dotnet restore` | Pass |
| Build | `dotnet build`: 0 warnings, 0 errors | Pass |
| Both migrations apply to a new database | Startup log: `Applying migration '20261203002450_InitialCreate'`, then `'20261204000636_AddTroubleshootingGuides'`. DB: `__EFMigrationsHistory` has both. | Pass |
| Exactly 12 demo tickets | DB: 12 rows, 3 per status, all 5 categories, 4 per priority, all `@example.com` | Pass |
| Exactly 6 guides | DB: IDs 1–6 with the specified titles and categories | Pass |
| Restart does not duplicate seed data | Two restarts: 0 migrations applied, 0 `INSERT INTO "Tickets"` | Pass |
| New tickets persist | Ticket #13 is present after restart with its Closed status | Pass |
| Status changes persist | Demo #2 is still In Progress after restart | Pass |
| Migrations remain valid | `dotnet ef migrations has-pending-model-changes`: "No changes have been made to the model since the last migration." `migrations list` shows both. | Pass |
| Database and build artifacts excluded from Git | `git check-ignore` and `git status --ignored` | Pass |
| Working `helpdesk.db` untouched | SHA-256 identical before and after; no `-wal`/`-shm` created | Pass |

---

## 8. Code quality and security review findings

| Area | Finding | Status |
|---|---|---|
| Server-side validation | Data annotations on `TicketInputModel`; `ModelState` checked before saving; enum values are validated by model binding (undefined and unparseable values are rejected over HTTP); the status POST checks `Enum.IsDefined` | OK. CRLF counting fixed (D-1). |
| Overposting | Separate input model; `Ticket` setters are private; the Details page binds only `NewStatus` | OK (now covered by tests) |
| Antiforgery | Razor Pages default. A POST without a token returns 400 on both forms. `Error` and `StatusCode` use `[IgnoreAntiforgeryToken]`, which is appropriate for re-executed error pages. | OK |
| Output encoding | No `Html.Raw`. User and guide content is Razor-encoded. Line breaks use `white-space: pre-line`, not HTML. | OK |
| Safe queries | All LINQ is parameterized. Search terms are parameters, and `%` and `_` are treated literally (tested). No raw SQL. | OK |
| Error handling | `InvalidOperationException` from `ChangeStatus` becomes a validation message. 404s re-execute to a friendly page. The production exception page was template developer text. | Fixed (D-3) |
| Sensitive information | No credentials or secrets; the connection string is a local file path. EF SQL logging shows statements without parameter values (sensitive-data logging off). `DetailedErrors` is Development only. | OK |
| Naming and maintainability | Matches the CONTEXT.md glossary. Small focused PageModels with XML comments. Display logic shared in `TicketDisplay`. | OK |
| Async database operations | All page handlers use async EF Core. The startup `Database.Migrate()` is synchronous, as the specification states. | OK |
| Dependencies and complexity | Two NuGet packages in the app and one in the tests. No service or repository layers (ADR 0002). | OK |
| Template leftovers (cosmetic) | Empty `wwwroot/js/site.js`; unused `button.accept-policy` rule in `_Layout.cshtml.css`; navbar brand reads "ITHelpDesk" | Not changed (no requirement impact) |
| Length check runs before trimming | `[StringLength]` counts surrounding spaces, which the browser also counts, so client and server agree | No change needed |

---

## 9. Defects identified and corrected

| ID | Severity | Defect | Root cause | Correction | Regression tests |
|---|---|---|---|---|---|
| **D-1** | Medium | A multiline description that the browser accepts as ≤ 2,000 characters could be **rejected by the server** with "Description must be 2000 characters or fewer." Reproduced over HTTP: 2,000 characters with 9 line breaks were rejected. | Browsers count a textarea line break as 1 character (`jquery.js:8340` strips `\r` before the `maxlength` check), but the HTML form-submission algorithm sends every line break as CRLF (2 characters). The server therefore counted 2,000 + *n*. This affects every browser and OS, not only Windows. | `TicketInputModel.Description` setter normalizes `\r\n` to `\n` during model binding, **before validation**. The server now counts exactly as the browser does. The 2,000 limit is unchanged and applies to the stored value (it is never exceeded). Descriptions are now stored with `\n`, matching the seed data. | 10 `TIM` cases and 1 `ST` test. On the unfixed source, 5 of them fail. |
| **D-2** | Low–Medium | Searching for text that contains an **accented capital letter, typed exactly as stored** (for example `Élodie` or `Écran`), found nothing (FR-4). | The term was lower-cased in .NET with full Unicode rules (`É`→`é`), but the column was lower-cased by SQLite's `lower()`, which only folds ASCII (`É` stays `É`), so the two never matched. | `Tickets/Index.cshtml.cs` also compares the term folded the same way SQLite folds it (ASCII letters only). This is a strict superset of the previous matches, so nothing that matched before stops matching. | `TL.Search_NonAsciiText_MatchesWhenTypedAsStored` (5 cases; the 2 exact-case cases failed before the fix) |
| **D-3** | Low | The exception page (used outside Development) was the template developer page. It told end users to switch the server to the Development environment, which does not meet SPEC §6.2 ("Friendly error … pages"). | Template content was never replaced. | `Pages/Error.cshtml` now shows a friendly message, the Request ID, and Home, Tickets, and Guides links. No exception details are shown. Verified over HTTP in the Production environment. | None (rendered markup only; verified over HTTP by Claude and confirmed in a browser by the developer) |

**Testing gaps closed:** the seeder with a pre-existing non-demo ticket (BR-9); persistence of a newly submitted ticket across a restart (AC-1.6); structural overposting protection (BR-3).

### 9.1 Investigated, no correction needed

- **HTTPS redirection warning** (`Failed to determine the https port for redirect.`). This appears only when the app runs with the `http` launch profile, which is the first profile and therefore the default for `dotnet run`, because no HTTPS endpoint exists then. Requests are served over HTTP normally (200, no redirect loop). With the `https` profile, `http://localhost:5035` returns **307 → `https://localhost:7240`**, HTTPS returns 200, and no warning is logged. This is expected template behavior and correct for local development, so the code is unchanged. On the test machine the ASP.NET Core development certificate exists but is **not trusted**, so browsers will show a certificate warning on the `https` profile until a person runs `dotnet dev-certs https --trust`.
- **Existing tickets with CRLF.** Tickets saved before the D-1 fix may contain `\r\n`. They display correctly (`pre-line`), were valid when saved, and need no migration. The working database was not inspected or modified.

---

## 10. Known limitations

These are intentional or accepted for a local prototype. They were documented, not changed.

1. **SQLite case-insensitive search has limited Unicode support.** Case folding is complete for ASCII letters. For other letters, a search matches when the accented letter is typed in the stored case, or when the stored letter is lower case. A lower-case accented letter does **not** match a stored capital (for example, `élodie` does not find `Élodie`, but `Élodie`, `ÉLODIE`, and `lodie` do). Full Unicode case-insensitivity would need ICU or a normalized search column, which is outside the scope.
2. **Simultaneous status updates use last-save-wins.** There is no concurrency token. Each POST reloads the ticket, so a stale form cannot bypass the transition rules. However, two requests that read the same status at the same moment (for example, Resolved → Closed and Resolved → In Progress) can both pass validation, and the later save wins.
3. **Shared access without authentication (ADR 0001).** Anyone can submit tickets and change any ticket's status.
4. **Automatic troubleshooting guide recommendations (S-2) are not implemented.** The Submit Ticket page has a static link to the guides instead.
5. **No automated browser (end-to-end) tests.** Rendered appearance, client-side (JavaScript) validation, and responsive layout are covered only by the developer's manual testing (§11). They are not protected against regressions by the automated suite.

---

## 11. Manual acceptance testing checklist

The checks below were **performed by the developer in a real browser** and reported as successful. Claude did not perform or observe them. They are recorded here as the developer confirmed them and are kept separate from the automated tests and HTTP verification in §5 and §6.

### 11.1 Developer-confirmed manual checks

- [x] **Dashboard:** statistics, summary cards, recent tickets, and navigation.
- [x] **Ticket submission and client-side validation** (errors shown by jQuery unobtrusive validation in the browser).
- [x] **Ticket confirmation:** the success message, the assigned ticket ID, the initial status, and timestamps.
- [x] **Ticket list:** searching, filtering, ordering, and ticket details.
- [x] **Status updates:** valid transitions, reopening, and closing tickets.
- [x] **Troubleshooting guides:** all six guides and category filtering.
- [x] **Friendly 404 pages.**
- [x] **Responsive layout** at desktop width and at a 390 px mobile width.
- [x] **Accessibility basics:** keyboard navigation, visible focus, and readability.
- [x] **Persistence:** tickets persist across application restarts.
- [x] **CRLF fix in a browser:** a 2,000-character multiline description was submitted successfully (D-1).
- [x] **Accented search:** searching for `Élodie` and `Écran` finds the matching tickets (D-2).
- [x] **Improved friendly error page** (D-3).

### 11.2 Not covered by the developer's reported checks

These items were not included in the developer's confirmation. Most are already verified by Claude's automated or HTTP testing (shown in brackets), but their in-browser behavior remains **Pending Manual Verification**. None of them is required for a local demonstration.

- [ ] Adding one character to the 2,000-character description is rejected by the browser (the 2,001-character case is covered by UT and HTTP).
- [ ] Clear Filters, the empty list state, and reloading a bookmarked filter URL (HTTP).
- [ ] A Closed ticket hides the status form (PM, HTTP).
- [ ] Each dashboard card opens a list with an equal count; dashboard counts change after a submission or status change; the empty dashboard state (PM, HTTP).
- [ ] Badge colors, and that badges convey meaning without relying on color (HTTP: badge text present).
- [ ] Description line breaks are shown on the details page (HTTP: `white-space: pre-line`).
- [ ] Dates display in local time in the `Dec 2, 2026 3:45 PM` format (CR).
- [ ] Seed data is not duplicated after a restart, checked in the browser (DB, fresh-install restarts).
- [ ] Screen reader or other assistive technology testing.
- [ ] Optional: the `https` profile after `dotnet dev-certs https --trust`.

---

## 12. Final assessment of application readiness

- All 9 functional requirements, 9 business rules, and S-1 are verified by Claude's automated tests and HTTP verification against a running fresh installation.
- The developer's manual browser testing confirmed the main user journeys, client-side validation, desktop and 390 px mobile layout, keyboard navigation and visible focus, persistence across restarts, and the three defect fixes (D-1, D-2, D-3) in a real browser.
- Three defects were found and corrected with minimal, targeted changes: D-1 (CRLF length), D-2 (accented-capital search), and D-3 (template error page). None required architecture, schema, or migration changes.
- Claude's final build succeeded with 0 warnings, and **184 of 184 tests pass, with 0 failed and 0 skipped**. The developer's independent `dotnet build` and `dotnet test` run produced the same result: build succeeded, 184 total, 184 passed, 0 failed, 0 skipped.
- Fresh installation, migrations, seeding (12 tickets and 6 guides), restart idempotency, and persistence were verified on an isolated database. Claude did not modify the working database.
- The minor in-browser checks listed in §11.2 were not reported by the developer. Their underlying behavior is covered by automated or HTTP testing.
- The known limitations in §10 still apply: limited Unicode case-insensitive search, shared access without authentication (ADR 0001), last-save-wins for simultaneous status updates, S-2 not implemented, and no automated browser testing.

**Assessment: the application is ready for demonstration as a local prototype using fictional data.** It is **not** ready for production deployment. Production use would need, at a minimum, authentication and authorization, concurrency control for status updates, and a production hosting, HTTPS, and data-protection setup, none of which is in scope for this prototype.
