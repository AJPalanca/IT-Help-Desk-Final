# IT Help Desk Ticket Management System — Specification

**Version:** 1.1
**Date:** 2026-12-03
**Status:** Implemented — core requirements and stretch feature S-1 (Dashboard). S-2 is not implemented.
**Revision 1.1:** records the implemented Dashboard (§10) and the actual testing approach (§9): automated tests now also cover database queries and PageModel behavior; rendered UI is verified manually. Functional requirements, architecture, and scope are unchanged.
**Related documents:** [CONTEXT.md](../CONTEXT.md) · [ADR 0001](adr/0001-shared-access-without-authentication.md) · [ADR 0002](adr/0002-direct-dbcontext-in-pagemodels.md) · [ARCHITECTURE.md](ARCHITECTURE.md) · [USER-GUIDE.md](USER-GUIDE.md) · [TEST-REPORT.md](TEST-REPORT.md)

The key words **MUST**, **SHOULD**, and **MAY** indicate requirement strength.

---

## 1. Project overview

A simple, professional web application for submitting and tracking IT support tickets, with self-service troubleshooting guides. It runs locally with fictional data. It is a single-user-experience application: everyone uses the same pages, and there is no authentication.

### 1.1 Objectives
1. Let employees submit IT support requests through a validated form.
2. Persist tickets in a SQLite database using Entity Framework Core.
3. Let users find, view, and track tickets.
4. Let tickets move through a controlled status workflow.
5. Reduce ticket volume by offering self-service troubleshooting guides.
6. Keep the codebase simple, clean, and maintainable, with automated tests for the core business rules and the database queries behind each page.

### 1.2 Technology stack

| Concern | Technology |
|---|---|
| Language / runtime | C#, .NET 10 |
| Web framework | ASP.NET Core Razor Pages |
| Data access | Entity Framework Core |
| Database | SQLite |
| Testing | MSTest |
| UI | Bootstrap (bundled with the template) |

### 1.3 Users
There is one shared audience with no roles (ADR 0001). Users act in two conceptual capacities:
- **Requester:** submits tickets, tracks them, and reads guides.
- **Technician:** reviews tickets and updates their status.

The system does not model or tell these apart.

---

## 2. Core functional requirements

| ID | Requirement |
|---|---|
| FR-1 | Users MUST be able to submit an IT support ticket through a validated form. |
| FR-2 | Submitted tickets MUST be stored persistently in SQLite via EF Core. |
| FR-3 | Users MUST be able to view a list of all tickets, newest first. |
| FR-4 | Users MUST be able to filter the ticket list by Status and Category, and search by title and requester name, in any combination. |
| FR-5 | Users MUST be able to view the full details of an individual ticket. |
| FR-6 | Users MUST be able to update a ticket's status, limited to the allowed transitions (§5). |
| FR-7 | Users MUST be able to browse troubleshooting guides, filter them by category, and read individual guides. |
| FR-8 | On first run, the system MUST seed 6 fictional troubleshooting guides and 12 fictional demo tickets, without duplicating or overwriting data on later runs. |
| FR-9 | The application MUST provide a home page with navigation to all core features. |

---

## 3. Nonfunctional requirements

| ID | Category | Requirement |
|---|---|---|
| NFR-1 | Simplicity | The architecture MUST avoid unnecessary layers. There MUST be no service, repository, or Unit of Work patterns (ADR 0002). |
| NFR-2 | Usability | The UI MUST be clean, professional, and consistent, using Bootstrap components. Forms MUST show clear validation messages next to the relevant fields. |
| NFR-3 | Responsiveness | Pages MUST be usable on desktop and mobile widths, using the Bootstrap grid and responsive tables. |
| NFR-4 | Accessibility | Form inputs MUST have associated labels. Badges MUST convey meaning through text, not color alone. Pages MUST use semantic headings. |
| NFR-5 | Security (baseline) | Forms MUST use ASP.NET Core antiforgery tokens (the default). Submission MUST bind to a separate input model to prevent overposting. All user content MUST be HTML-encoded on output (the Razor default). There MUST be no raw HTML rendering of user or guide content. |
| NFR-6 | Reliability | Invalid input or invalid status transitions MUST produce user-friendly messages, never unhandled exceptions. A missing ticket or guide MUST return a 404 page. |
| NFR-7 | Data integrity | Business rules MUST be enforced in the domain model (`Ticket`), not only in the UI. |
| NFR-8 | Time handling | All timestamps MUST be stored in UTC and displayed in server local time (e.g. `Dec 2, 2026 3:45 PM`). |
| NFR-9 | Data | All seeded data MUST be fictional. |
| NFR-10 | Portability | The app MUST run locally with `dotnet run`, using only NuGet packages and no external services. The database MUST be created and migrated automatically at startup. |
| NFR-11 | Source control | SQLite database files (`*.db`, `*.db-journal`, `*.db-wal`, `*.db-shm`) MUST be excluded from Git. EF Core migrations MUST be tracked in Git. |
| NFR-12 | Maintainability | Code MUST use dependency injection, async EF Core operations where appropriate, nullable reference types, and clear naming that matches the [CONTEXT.md](../CONTEXT.md) glossary. |

---

## 4. Database design

The database is SQLite. The connection string is in `appsettings.json` (`Data Source=helpdesk.db`), and the schema is managed by EF Core migrations. Enums are stored as **readable strings** (`HasConversion<string>()`). There are no lookup tables.

### 4.1 Enums

| Enum | Values (display name) |
|---|---|
| `TicketCategory` | `Hardware`, `Software`, `Network`, `AccountAccess` ("Account/Access"), `Other` |
| `TicketPriority` | `Low`, `Medium`, `High` |
| `TicketStatus` | `Open`, `InProgress` ("In Progress"), `Resolved`, `Closed` |

### 4.2 Ticket (table `Tickets`)

| Field | Type | Nullable | Constraints | Set by |
|---|---|---|---|---|
| `Id` | int | No | Primary key, auto-increment | System |
| `Title` | string | No | Max 100 | Requester |
| `Description` | string | No | Max 2000 | Requester |
| `RequesterName` | string | No | Max 100 | Requester |
| `RequesterEmail` | string | No | Max 200, valid email format | Requester |
| `Category` | `TicketCategory` (string) | No | Must be explicitly selected | Requester |
| `Priority` | `TicketPriority` (string) | No | Defaults to `Medium` in the form | Requester |
| `Status` | `TicketStatus` (string) | No | `Open` on creation | System |
| `CreatedAt` | DateTime (UTC) | No | Set on creation | System |
| `UpdatedAt` | DateTime (UTC) | No | Equals `CreatedAt` on creation; updated on each valid status change | System |

### 4.3 TroubleshootingGuide (table `TroubleshootingGuides`)

| Field | Type | Nullable | Constraints |
|---|---|---|---|
| `Id` | int | No | Primary key |
| `Title` | string | No | Max 150 |
| `Category` | `TicketCategory` (string) | No | Reuses the ticket category enum |
| `Summary` | string | No | Max 300 |
| `Content` | string | No | Plain text; numbered steps separated by line breaks |

There are no relationships between the two tables. They share only the `TicketCategory` enum.

### 4.4 Seed data

| Data | Mechanism | Rule |
|---|---|---|
| 6 troubleshooting guides | EF Core `HasData` (included in migrations) | Fixed IDs; fictional content |
| 12 demo tickets | Startup seeder, run after `Database.Migrate()` | Inserted **only if the Tickets table is empty**; must cover every category, priority, and status; timestamps relative to the current UTC time; fictional names and emails (e.g. `@example.com`) |

Seeded guides:
1. Reset Your Password (AccountAccess)
2. Troubleshoot Wi-Fi Connectivity (Network)
3. Troubleshoot Printer Problems (Hardware)
4. Fix Outlook Not Opening (Software)
5. Troubleshoot a Slow Computer (Hardware)
6. Install an Application (Software)

---

## 5. Ticket status workflow and business rules

### 5.1 State diagram

```
Open ──► InProgress ──► Resolved ──► Closed (final)
              ▲             │
              └─────────────┘  (reopen)
```

### 5.2 Allowed transitions

| From | Allowed to |
|---|---|
| Open | InProgress |
| InProgress | Resolved |
| Resolved | Closed, InProgress |
| Closed | *(none)* |

### 5.3 Rules

| ID | Rule |
|---|---|
| BR-1 | Tickets MUST be created via `Ticket.Create(title, description, requesterName, requesterEmail, category, priority, utcNow)`. |
| BR-2 | A new ticket MUST have `Status = Open` and `CreatedAt = UpdatedAt = utcNow` (UTC). |
| BR-3 | `Id`, `Status`, `CreatedAt`, and `UpdatedAt` MUST NOT be settable from form input. |
| BR-4 | `Ticket.GetAllowedTransitions(status)` MUST return exactly the allowed target statuses in §5.2. |
| BR-5 | `Ticket.ChangeStatus(newStatus, utcNow)` with an allowed target MUST set `Status = newStatus` and `UpdatedAt = utcNow`. |
| BR-6 | `ChangeStatus` with the current status MUST be a no-op. `UpdatedAt` MUST NOT change. |
| BR-7 | `ChangeStatus` with any other target, including skipping steps or any change from Closed, MUST throw `InvalidOperationException` and leave the ticket unchanged. |
| BR-8 | The UI MUST offer only allowed transitions. A server-side rejection MUST be shown as a validation message. |
| BR-9 | The demo ticket seeder MUST NOT insert, modify, or delete tickets when any tickets exist. |

---

## 6. Page requirements and navigation

### 6.1 Navigation
The top navbar (shared `_Layout`) contains: **Home · Submit Ticket · Tickets · Troubleshooting Guides**. The template Privacy page and its links MUST be removed.

### 6.2 Pages

| Page | Route | Purpose |
|---|---|---|
| Home | `/` | IT Help Desk Dashboard (stretch S-1, implemented — see §10): welcome text, quick actions to the core features, and live ticket statistics |
| Submit Ticket | `/Tickets/Create` | Ticket submission form |
| Tickets | `/Tickets` | Filterable, searchable ticket list |
| Ticket Details | `/Tickets/Details/{id}` | Full ticket view and status update |
| Troubleshooting Guides | `/Guides` | Guide list with category filter |
| Guide Details | `/Guides/Details/{id}` | Single guide |
| Error / Not Found | — | Friendly error and 404 pages |

### 6.3 Submit Ticket
- A static link at the top of the form: "Check our troubleshooting guides first" → `/Guides`.
- Fields: Title, Description (textarea), Requester Name, Requester Email, Category (dropdown with a "Select a category" placeholder and no default), Priority (dropdown, defaults to Medium).
- Binds to a dedicated input model with data annotations: `[Required]`, `[StringLength]`, `[EmailAddress]`.
- Client-side (jQuery unobtrusive validation) and server-side validation.
- **Invalid:** redisplays with input preserved and per-field errors.
- **Valid:** creates the ticket via `Ticket.Create`, saves it, and redirects (POST-Redirect-GET) to `/Tickets/Details/{id}`. TempData success message: "Ticket #N submitted successfully. Keep this number to track your request."

### 6.4 Tickets list
- Query-string parameters: `status`, `category`, `search`. All optional and combinable.
- `search` matches `Title` or `RequesterName` (case-insensitive, contains).
- Ordered by `CreatedAt` descending.
- Includes a filter form (GET) with Status and Category dropdowns ("All" option), a search box, a Filter button, and a **Clear Filters** link to `/Tickets`.
- Table columns: **#Id, Title, Requester, Category, Priority, Status, Created.**
- Priority badges: Low = secondary, Medium = warning, High = danger.
- Status badges: Open = primary, In Progress = info, Resolved = success, Closed = dark.
- Each row (title or id) links to the details page.
- Empty state: "No tickets match your filters." with a Clear Filters link.

### 6.5 Ticket Details
- Shows all 10 fields read-only in a Bootstrap card. The description preserves line breaks.
- Shows the TempData success message when present.
- **Status update form** (POST), shown only when the ticket is not Closed:
  - a dropdown populated from `GetAllowedTransitions(currentStatus)`, plus a **Save Status** button;
  - on success, redirects (POST-Redirect-GET) back to the same page with "Status updated to {status}.";
  - if `InvalidOperationException` is thrown, redisplays the page with a validation message;
  - a POST for a nonexistent ticket id returns 404.
- **Closed:** the form is hidden and this message is shown: "This ticket is closed and can no longer be updated."
- Includes a **Back to Tickets** link.
- An unknown id returns **404** and renders the friendly Not Found page.

### 6.6 Troubleshooting Guides
- **List:** an optional `category` query-string filter with a Clear option; cards or a list showing Title, Category badge, and Summary, each linking to the detail page; an empty-state message when no guides match.
- **Detail:** Title, Category, and Content rendered as encoded plain text, with line breaks preserved (e.g. `white-space: pre-line`), plus a Back to Guides link. An unknown id returns 404.

---

## 7. System architecture

```
Browser
   │  HTTP (GET / POST + antiforgery)
   ▼
Razor Pages (PageModels)  ── inject ──►  AppDbContext (EF Core)  ──►  SQLite (helpdesk.db)
   │                                          │
   └── call domain methods ──►  Ticket entity (Create, ChangeStatus, GetAllowedTransitions)
```

- **Projects:** `ITHelpDesk` (web) and `ITHelpDesk.Tests` (MSTest, references `ITHelpDesk`), in one solution file.
- **Suggested folder layout (`ITHelpDesk`):**
  - `Models/`: `Ticket`, `TroubleshootingGuide`, the enums
  - `Data/`: `AppDbContext`, `SeedData` (demo ticket seeder)
  - `Migrations/`: EF Core migrations (tracked in Git)
  - `Pages/Tickets/`: `Index`, `Create`, `Details`
  - `Pages/Guides/`: `Index`, `Details`
- **Data access:** `AppDbContext` is registered with `AddDbContext` and injected directly into PageModels. Queries live in the PageModel that uses them, with async EF Core calls where appropriate (ADR 0002).
- **Domain logic:** lives in the `Ticket` entity as pure C# with no database dependency. Time is passed as a parameter (`utcNow`) for deterministic tests.
- **Startup (`Program.cs`):** register the DbContext, apply migrations with `Database.Migrate()`, run the demo ticket seeder, and configure the Razor Pages pipeline. A status-code page shows a friendly 404.

---

## 8. Acceptance criteria

### AC-1 Submit ticket (FR-1, FR-2)
- [ ] Given valid input, submitting creates a ticket with Status Open and `CreatedAt == UpdatedAt` (UTC), then redirects to its details page with the message "Ticket #N submitted successfully…".
- [ ] Given any missing required field, an over-length field, or an invalid email, the form redisplays with input preserved and a message next to each invalid field. No ticket is created.
- [ ] Priority defaults to Medium. Category has no default and must be selected.
- [ ] Posting `Status`, `CreatedAt`, `UpdatedAt`, or `Id` values has no effect.
- [ ] The form displays a link to the troubleshooting guides.
- [ ] The ticket still exists after the application restarts.

### AC-2 Ticket list (FR-3, FR-4)
- [ ] All tickets are listed, newest first, with the 7 specified columns and colored badges.
- [ ] Filtering by Status and/or Category, and searching by title or requester name, works individually and in combination.
- [ ] Filters appear in the URL, and reloading or bookmarking the URL reproduces the results.
- [ ] Clear Filters returns the unfiltered list.
- [ ] A helpful message is shown when nothing matches.
- [ ] Each row links to the correct details page.

### AC-3 Ticket details (FR-5)
- [ ] All 10 fields are displayed correctly. The description preserves line breaks.
- [ ] A Back to Tickets link is present.
- [ ] A nonexistent id returns the friendly 404 page.

### AC-4 Status update (FR-6)
- [ ] The dropdown lists only allowed transitions for the current status.
- [ ] Saving a valid transition updates the status and `UpdatedAt`, then shows a success message.
- [ ] A tampered request with an invalid transition shows a validation message and leaves the ticket unchanged.
- [ ] For a Closed ticket, the form is hidden and the closed message is shown.

### AC-5 Troubleshooting guides (FR-7)
- [ ] All 6 seeded guides are listed with title, category, and summary.
- [ ] The category filter shows only matching guides and can be cleared.
- [ ] Each guide's detail page shows clearly formatted plain-text steps.
- [ ] A nonexistent guide id returns 404.
- [ ] No create, edit, or delete UI exists.

### AC-6 Seeding (FR-8)
- [ ] On first run with no database, the database is created and contains 6 guides and 12 demo tickets covering all categories, priorities, and statuses.
- [ ] Restarting the app does not duplicate or modify any tickets or guides.
- [ ] All seed data is fictional.

### AC-7 Navigation and home (FR-9)
- [ ] The navbar contains Home, Submit Ticket, Tickets, and Troubleshooting Guides. The Privacy page is removed.
- [ ] The home page links to all core features.

### AC-8 Quality
- [ ] `dotnet build` succeeds.
- [ ] `dotnet test` passes all tests.
- [ ] `.db`, `.db-journal`, `.db-wal`, and `.db-shm` files are not tracked by Git. Migrations are tracked.

---

## 9. Testing requirements

All automated tests are MSTest tests in `ITHelpDesk.Tests` and run with `dotnet test`. Testing has three layers:

| Layer | What it covers | How |
|---|---|---|
| Unit tests (§9.1) | Business rules on the `Ticket` entity and other pure C# code | MSTest, no database |
| Query and PageModel tests (§9.2) | Database queries and Razor PageModel behavior | MSTest, isolated in-memory SQLite database |
| Manual and HTTP verification (§9.3) | Rendered UI, navigation, and responsive layout | Browser and ad hoc HTTP scripts against a copy of the database |

There are **no automated browser (end-to-end) UI tests**.

### 9.1 Automated unit tests (MSTest, no database)
The core business-rule tests are pure unit tests against the `Ticket` entity, with no database.

| Area | Required tests |
|---|---|
| Creation defaults | `Create` sets Status Open; `CreatedAt` and `UpdatedAt` both equal the supplied UTC `utcNow`; user-entered fields are assigned correctly |
| Valid transitions | Open→InProgress, InProgress→Resolved, Resolved→Closed, Resolved→InProgress each update `Status` and `UpdatedAt` |
| Invalid transitions | Skipping steps (e.g. Open→Resolved, Open→Closed, InProgress→Closed), backward moves (e.g. InProgress→Open), and any change from Closed each throw `InvalidOperationException` and leave `Status` and `UpdatedAt` unchanged |
| Same-status no-op | `ChangeStatus(currentStatus)` does not throw and leaves `UpdatedAt` unchanged |
| Allowed transitions | `GetAllowedTransitions` returns exactly the expected set for each of the 4 statuses |

Data-driven tests (`[DataRow]`) SHOULD be used for the transition matrices.

Other unit tests cover the submission input model's validation (required fields, length limits, email format, Priority default), `TicketDisplay` display names and badge classes, and the demo ticket seed data (12 tickets covering every category, priority, and status, with fictional `@example.com` emails).

### 9.2 Automated query and PageModel tests (MSTest, in-memory SQLite)
Razor PageModels are constructed directly with an `AppDbContext` connected to an isolated in-memory SQLite database (two persistence tests use uniquely named temporary database files instead). The app's migrations are applied, and demo tickets are seeded where needed. There is no web server or browser, so these tests check PageModel results and data, not rendered HTML.

| Area | Covered behavior |
|---|---|
| Submit Ticket | Valid submission saves an Open ticket with UTC timestamps and redirects with the success message; invalid input redisplays the form and creates no ticket |
| Ticket list | Newest-first ordering; case-insensitive partial search on title and requester name; Status and Category filters, individually and combined; ignored blank or undefined values; listing does not modify tickets |
| Ticket details and status update | Only allowed transitions are offered; valid transitions persist `Status` and `UpdatedAt`; same status is a no-op; invalid, missing, or tampered transitions show a validation message and change nothing; Closed tickets cannot change; unknown ids return 404; a status change persists across a restart and appears in the ticket list filters |
| Troubleshooting guides | Listing, category filter, details, unknown id returns 404; guides are seeded exactly once by the migrations |
| Dashboard (S-1) | Total and per-status counts; active counts by Category and Priority excluding Closed tickets; zero-count categories and priorities; the five most recent tickets and their ordering; empty database; counts after a new ticket and after status changes; loading does not modify tickets |

### 9.3 Manual browser testing and HTTP verification
Rendered UI behavior is verified manually in a browser and with ad hoc HTTP verification scripts (not part of the repository or `dotnet test`). Verification runs against a **copy** of the database, never the working `helpdesk.db`.

Manual test checklist:
- [ ] Submit a valid ticket. Verify the redirect, the message, and the stored values.
- [ ] Submit invalid forms (empty, too long, bad email, no category). Verify errors and preserved input.
- [ ] Restart the app. Verify tickets persist and seed data is not duplicated.
- [ ] Ticket list: each filter, the search, the combinations, Clear Filters, the empty state, and bookmarkable URLs.
- [ ] Status updates through the UI for every allowed transition. Closed tickets hide the form.
- [ ] A tampered status POST shows a validation message.
- [ ] 404 for nonexistent ticket and guide ids.
- [ ] Guides: list, category filter, detail formatting.
- [ ] Responsive layout at a mobile width.
- [ ] Dashboard: each summary card opens the matching ticket list, and its count equals the number of tickets listed there.
- [ ] Dashboard: quick actions and recent-ticket links open the correct pages.
- [ ] Dashboard: counts change after submitting a ticket and after status changes, once the page is reloaded.
- [ ] Dashboard: empty-state message when no tickets exist; badges and summaries readable without relying on color.

---

## 10. Optional stretch features
These are to be implemented **only after all core requirements and acceptance criteria are met.**

### S-1 Dashboard (replaces the core home page at `/`)
- Five count cards: **Total, Open, In Progress, Resolved, Closed**. Each links to the matching filter (`/Tickets`, `/Tickets?status=Open`, …).
- Active ticket counts (Open + In Progress + Resolved) grouped by **Category** and by **Priority**, shown in Bootstrap tables.
- The **5 most recent tickets**, linked to their details pages.
- Quick-action buttons: **Submit a Ticket, View Tickets, Browse Guides**.
- Bootstrap components only, with no charting libraries. Statistics are calculated directly from the database.

**Status: Implemented.** Implementation notes:
- The page is titled **IT Help Desk Dashboard**, with a short welcome message. It replaces the default template content at `/`.
- The quick actions are labelled **Submit Ticket**, **View Tickets**, and **Troubleshooting Guides**.
- The count cards are whole-card links that reuse the ticket list's existing `status` query-string parameter. Status cards show the standard status badge.
- The grouped summaries are Bootstrap tables listing every Category and every Priority, including those with zero active tickets. Each row shows the count, a Bootstrap progress bar, and the percentage of active tickets as text. Priority rows use the standard priority badges.
- The recent-tickets table shows Ticket ID, Title, Category, Priority, Status, and Created date. It uses the same ordering as the ticket list (`CreatedAt` descending, then `Id` descending), includes Closed tickets, and shows an empty-state message when no tickets exist.
- **Live statistics:** the home PageModel injects `AppDbContext` (ADR 0002) and runs two asynchronous, read-only (`AsNoTracking`) EF Core queries on every request:
  1. one grouped count by Status, Category, and Priority, from which the total, per-status, and active-by-Category and active-by-Priority counts are summed, so all counts come from one consistent snapshot;
  2. one query for the five most recently created tickets.
- Nothing is cached or hardcoded, so a reload reflects newly submitted tickets and status changes. The dashboard never modifies tickets.
- Display names, badge colors, and dates reuse the `TicketDisplay` helper shared with the ticket pages.
- No new dependencies, services, or schema changes.

### S-2 Dynamic guide recommendations
- On the Submit Ticket page, show guides matching the selected Category.

**Status: Not implemented.**

---

## 11. Out of scope
- Authentication, authorization, user accounts, and roles
- Production deployment
- Technician records and ticket assignment
- File attachments
- Comments, resolution notes, and status history
- Editing or deleting tickets (other than status changes)
- Creating, editing, or deleting troubleshooting guides
- Lookup tables for Category, Priority, or Status
- Pagination and clickable column sorting
- Charts and charting libraries
- Service layer, repository, and Unit of Work patterns
- Email notifications
- Automated browser (end-to-end) UI tests (rendered pages, navigation, and responsive layout are verified manually, §9.3; queries and PageModel behavior are covered by automated tests, §9.2)
