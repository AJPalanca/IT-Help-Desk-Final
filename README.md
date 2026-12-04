# IT Help Desk Ticket Management System

A locally run web application for submitting and tracking IT support tickets, with a self-service library of troubleshooting guides. It is built with ASP.NET Core Razor Pages, Entity Framework Core, and SQLite.

> **Prototype notice.** This is a local prototype that uses fictional data only. It has no authentication and is not intended for production deployment. See [Known limitations](#known-limitations).

---

## Contents

- [Purpose](#purpose)
- [Features](#features)
- [Technology stack](#technology-stack)
- [Prerequisites](#prerequisites)
- [Getting started](#getting-started)
- [Database migrations and seed data](#database-migrations-and-seed-data)
- [Running the automated tests](#running-the-automated-tests)
- [Project structure](#project-structure)
- [Documentation](#documentation)
- [Known limitations](#known-limitations)
- [Potential future enhancements](#potential-future-enhancements)

---

## Purpose

Employees need a simple way to report IT problems and follow their progress, and IT staff need a controlled way to move those requests through a workflow. Many common problems can also be fixed without a ticket. This application:

1. Lets employees submit IT support requests through a validated form.
2. Stores tickets persistently in a SQLite database.
3. Lets anyone find, view, and track tickets.
4. Moves tickets through a controlled status workflow (Open → In Progress → Resolved → Closed, with reopening).
5. Offers self-service troubleshooting guides to reduce ticket volume.

## Features

### Core features

| Feature | Page | Description |
|---|---|---|
| Submit a ticket | `/Tickets/Create` | Form with Title, Description, Requester Name, Requester Email, Category, and Priority. Client-side and server-side validation. On success, redirects to the new ticket with its ticket number. |
| View and track tickets | `/Tickets` | All tickets, newest first, with colored Priority and Status badges. Search by title or requester name, filter by Status and Category, in any combination. Filters are kept in the URL so results can be bookmarked. |
| Ticket details | `/Tickets/Details/{id}` | All ticket fields, including created and last-updated times. A friendly 404 page for unknown ticket numbers. |
| Update ticket status | `/Tickets/Details/{id}` | A dropdown offering only the allowed next statuses. Invalid or tampered requests are rejected with a message. Closed tickets cannot be changed. |
| Troubleshooting guides | `/Guides`, `/Guides/Details/{id}` | Six read-only guides with a Category filter and step-by-step detail pages. |
| Seeded demo data | — | 6 guides and 12 fictional demo tickets covering every category, priority, and status. |

### Implemented stretch feature: IT Help Desk Dashboard

The home page (`/`) is the **IT Help Desk Dashboard** (stretch feature S-1 in the [specification](docs/SPEC.md#10-optional-stretch-features)):

- Quick actions: **Submit Ticket**, **View Tickets**, **Troubleshooting Guides**.
- Five summary cards (Total, Open, In Progress, Resolved, Closed), each linking to the matching filtered ticket list.
- Active ticket counts (all tickets that are not Closed) by Category and by Priority, with progress bars and percentages.
- The five most recently created tickets.
- Statistics are calculated live from the database on every page load.

### Not implemented

- **Automatic troubleshooting guide recommendations** (stretch feature S-2). The Submit Ticket page shows a static link to the guides instead.

## Technology stack

| Concern | Technology | Version (from the repository) |
|---|---|---|
| Language / runtime | C# on .NET 10 | Target framework `net10.0` |
| Web framework | ASP.NET Core Razor Pages | .NET 10 |
| Data access | Entity Framework Core | `Microsoft.EntityFrameworkCore.Sqlite` 10.0.15, `Microsoft.EntityFrameworkCore.Design` 10.0.15 |
| Database | SQLite | File database `helpdesk.db` |
| Migrations tooling | `dotnet-ef` local tool | 10.0.15 (`dotnet-tools.json`) |
| Testing | MSTest | `MSTest` 4.0.2 |
| UI | Bootstrap, jQuery, jQuery Validation (unobtrusive) | Bootstrap 5.3.3, jQuery 3.7.1 (bundled in `wwwroot/lib`) |

No external services, CDNs, or charting libraries are used.

## Prerequisites

- **.NET 10 SDK.** The project was built and tested with SDK 10.0.403. Check your version with:

  ```bash
  dotnet --version
  ```

- **Git**, to clone the repository.
- A modern web browser.
- *Optional:* the `dotnet-ef` tool, only if you want to inspect or create migrations. It is pinned in `dotnet-tools.json` and installed with `dotnet tool restore`. It is **not** needed to run the application.

## Getting started

### 1. Clone the repository

```bash
git clone https://github.com/AJPalanca/IT-Help-Desk-Final.git
cd IT-Help-Desk-Final
```

### 2. Restore dependencies

From the repository root (the folder containing `ITHelpDesk.slnx`):

```bash
dotnet restore
```

This restores the NuGet packages for both the web project and the test project. Front-end libraries (Bootstrap, jQuery, jQuery Validation) are already included in `ITHelpDesk/wwwroot/lib`, so no separate front-end install step is required.

### 3. Build

```bash
dotnet build
```

The build should finish with `0 Warning(s)` and `0 Error(s)`.

### 4. Run the application

Run the web project from its own folder, so that the SQLite database file is created inside `ITHelpDesk/`:

```bash
cd ITHelpDesk
dotnet run
```

`dotnet run` uses the first launch profile (`http`) in `ITHelpDesk/Properties/launchSettings.json`. When you see `Now listening on: http://localhost:5035`, open:

**<http://localhost:5035>**

Press `Ctrl+C` in the terminal to stop the application.

> **Notes**
> - With the `http` profile, the log shows the warning `Failed to determine the https port for redirect.` This is expected for local HTTP-only development and does not affect the application (see [TEST-REPORT.md §9.1](docs/TEST-REPORT.md#91-investigated-no-correction-needed)).
> - To use HTTPS instead, run `dotnet run --launch-profile https` and open <https://localhost:7240>. Your browser will show a certificate warning unless the ASP.NET Core development certificate is trusted (`dotnet dev-certs https --trust`).
> - The SQLite connection string is `Data Source=helpdesk.db` (in `ITHelpDesk/appsettings.json`). This is a relative path, so the database file is created in the folder you run the application from.

## Database migrations and seed data

No manual database setup is needed. Every time the application starts, `Program.cs`:

1. **Applies EF Core migrations** with `Database.Migrate()`. On first run this creates `helpdesk.db` and applies both migrations in `ITHelpDesk/Migrations/`:
   - `20261203002450_InitialCreate`: the `Tickets` table.
   - `20261204000636_AddTroubleshootingGuides`: the `TroubleshootingGuides` table and its six seeded guides.
2. **Seeds 12 fictional demo tickets**, but **only when the `Tickets` table is empty**. Existing tickets are never inserted over, modified, or deleted, so restarting the application does not duplicate data.

| Seed data | Mechanism | When it is inserted |
|---|---|---|
| 6 troubleshooting guides | EF Core `HasData`, part of the `AddTroubleshootingGuides` migration | Once, when that migration is applied |
| 12 demo tickets | `SeedData.SeedDemoTicketsAsync` at startup | Only if there are no tickets; timestamps are relative to the current time |

**To start again with fresh demo data**, stop the application and delete `ITHelpDesk/helpdesk.db` (plus any `helpdesk.db-shm` or `helpdesk.db-wal` files next to it). The next start recreates the database. This permanently deletes every ticket in that database.

Database files (`*.db`, `*.db-journal`, `*.db-wal`, `*.db-shm`) are excluded from Git by `.gitignore`. Migrations are tracked in Git.

## Running the automated tests

From the repository root:

```bash
dotnet test
```

Expected result: **184 tests, 184 passed, 0 failed, 0 skipped.**

The tests do **not** use or modify `ITHelpDesk/helpdesk.db`. Database tests use isolated in-memory SQLite databases (and, for the two restart tests, uniquely named temporary database files) with the application's migrations applied.

| Test layer | Test classes | What is covered |
|---|---|---|
| Unit tests (no database) | `TicketTests`, `TicketInputModelTests`, `TicketDisplayTests`, `SeedDataTests` (unit cases), `GuideSeedDataTests` (unit cases) | Ticket creation defaults, every allowed and disallowed status transition, input validation, display names and badge classes, seed data content |
| PageModel and query tests (in-memory SQLite) | `SubmitTicketPageTests`, `TicketListPageTests`, `TicketStatusUpdatePageTests`, `GuidePageTests`, `DashboardPageTests`, plus database cases in `SeedDataTests` and `GuideSeedDataTests` | Ticket submission, search and filters, status updates, guides, dashboard statistics, seeding, and persistence |

Rendered pages, client-side (JavaScript) validation, and responsive layout are **not** covered by automated tests. They were verified manually in a browser by the developer, and rendered markup was checked with ad hoc HTTP scripts. See [TEST-REPORT.md](docs/TEST-REPORT.md) for the full results.

## Project structure

```text
IT-Help-Desk-Final/
├── ITHelpDesk.slnx                  # Solution file (web project + test project)
├── dotnet-tools.json                # Local tool manifest (dotnet-ef 10.0.15)
├── CONTEXT.md                       # Domain glossary, business rules, and scope
├── README.md
├── docs/
│   ├── SPEC.md                      # Formal specification
│   ├── ARCHITECTURE.md              # Technical architecture
│   ├── USER-GUIDE.md                # End-user instructions
│   ├── TEST-REPORT.md               # Final QA and regression test report
│   ├── KNOWLEDGE-ACQUIRED.md        # Technical knowledge demonstrated in the project
│   └── adr/
│       ├── 0001-shared-access-without-authentication.md
│       └── 0002-direct-dbcontext-in-pagemodels.md
├── ITHelpDesk/                      # ASP.NET Core Razor Pages web application
│   ├── Program.cs                   # Service registration, migrations, seeding, request pipeline
│   ├── appsettings.json             # SQLite connection string
│   ├── Properties/launchSettings.json
│   ├── Data/
│   │   ├── AppDbContext.cs          # EF Core context and model configuration
│   │   ├── GuideSeedData.cs         # The six troubleshooting guides (HasData)
│   │   └── SeedData.cs              # The 12 demo tickets (startup seeder)
│   ├── Migrations/                  # EF Core migrations (tracked in Git)
│   ├── Models/
│   │   ├── Ticket.cs                # Ticket entity and status transition rules
│   │   ├── TroubleshootingGuide.cs
│   │   ├── TicketCategory.cs
│   │   ├── TicketPriority.cs
│   │   └── TicketStatus.cs
│   ├── Pages/
│   │   ├── Index.cshtml(.cs)        # IT Help Desk Dashboard (home page)
│   │   ├── Tickets/
│   │   │   ├── Create.cshtml(.cs)   # Submit Ticket
│   │   │   ├── Index.cshtml(.cs)    # Ticket list, search, and filters
│   │   │   ├── Details.cshtml(.cs)  # Ticket details and status update
│   │   │   ├── TicketInputModel.cs  # Submission input model and validation
│   │   │   └── TicketDisplay.cs     # Display names, badge classes, date format
│   │   ├── Guides/
│   │   │   ├── Index.cshtml(.cs)    # Guide list and category filter
│   │   │   └── Details.cshtml(.cs)  # Guide details
│   │   ├── StatusCode.cshtml(.cs)   # Friendly 404 and status-code page
│   │   ├── Error.cshtml(.cs)        # Friendly error page (outside Development)
│   │   └── Shared/                  # _Layout and validation scripts partial
│   └── wwwroot/                     # CSS, JavaScript, and bundled libraries
└── ITHelpDesk.Tests/                # MSTest project
    ├── TicketTests.cs
    ├── TicketInputModelTests.cs
    ├── TicketDisplayTests.cs
    ├── SeedDataTests.cs
    ├── GuideSeedDataTests.cs
    ├── SubmitTicketPageTests.cs
    ├── TicketListPageTests.cs
    ├── TicketStatusUpdatePageTests.cs
    ├── GuidePageTests.cs
    ├── DashboardPageTests.cs
    └── MSTestSettings.cs
```

## Documentation

| Document | Contents |
|---|---|
| [docs/USER-GUIDE.md](docs/USER-GUIDE.md) | How to use the application: dashboard, tickets, status updates, and guides |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Architecture, data model, data flows, validation, security, and diagrams |
| [docs/SPEC.md](docs/SPEC.md) | Formal requirements, business rules, and acceptance criteria |
| [CONTEXT.md](CONTEXT.md) | Domain glossary, business rules, workflows, and scope |
| [docs/TEST-REPORT.md](docs/TEST-REPORT.md) | Final regression testing, traceability matrix, defects, and limitations |
| [docs/KNOWLEDGE-ACQUIRED.md](docs/KNOWLEDGE-ACQUIRED.md) | Technical knowledge demonstrated in the project, with evidence |
| [ADR 0001](docs/adr/0001-shared-access-without-authentication.md) | Shared access without authentication |
| [ADR 0002](docs/adr/0002-direct-dbcontext-in-pagemodels.md) | Direct `DbContext` access in Razor PageModels |

## Known limitations

These are accepted for a local prototype and are documented in [TEST-REPORT.md §10](docs/TEST-REPORT.md#10-known-limitations).

1. **No authentication or authorization** ([ADR 0001](docs/adr/0001-shared-access-without-authentication.md)). Anyone who can open the application can submit tickets and change any ticket's status. Requesters are identified only by the name and email typed on the ticket.
2. **Not production ready.** There is no production deployment, hosting, or data-protection configuration.
3. **Limited Unicode case-insensitive search.** Search is fully case-insensitive for ASCII letters. For accented letters, a search matches when typed in the stored case (for example, `Élodie` finds `Élodie`), but a lower-case accented letter does not match a stored capital (`élodie` does not find `Élodie`).
4. **No concurrency protection.** Two simultaneous status updates on the same ticket use last-save-wins. The transition rules are still enforced on each request.
5. **Automatic troubleshooting guide recommendations (S-2) are not implemented.**
6. **No automated browser (end-to-end) tests.** Rendered UI, client-side validation, and responsive layout are verified manually only.
7. **Out of scope by design:** ticket editing or deletion (other than status changes), ticket assignment, comments and status history, attachments, email notifications, guide editing, pagination, and column sorting.

## Potential future enhancements

These are ideas only and are not implemented:

- Authentication and role-based authorization with ASP.NET Core Identity, linking tickets to user accounts (the future path described in [ADR 0001](docs/adr/0001-shared-access-without-authentication.md)).
- Category-based troubleshooting guide recommendations on the Submit Ticket page (S-2).
- An optimistic concurrency token on tickets to reject conflicting status updates.
- Full Unicode case-insensitive search, for example through a normalized search column.
- Technician assignment, comments, resolution notes, and status history.
- Pagination and sortable columns on the ticket list.
- Automated browser (end-to-end) tests.
- Email notifications when a ticket's status changes.
