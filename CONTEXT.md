# IT Help Desk — Domain Context

A simple, locally run IT Help Desk Ticket Management System. Employees submit IT support tickets, track them, and use self-service troubleshooting guides. All data is fictional. No authentication; no production deployment.

**Tech stack:** C#, .NET 10, ASP.NET Core Razor Pages, Entity Framework Core, SQLite, MSTest, Bootstrap.

---

## Glossary

| Term | Meaning |
|---|---|
| **Ticket** | A single IT support request submitted by a requester. |
| **Requester** | The person who submitted a ticket. Identified only by the free-text name and email on the ticket — not a user account. |
| **Technician** | Conceptual IT staff role that works tickets. Not modelled in the system; anyone can perform technician actions (see ADR 0001). |
| **Category** | Area of the problem: `Hardware`, `Software`, `Network`, `AccountAccess` (displayed "Account/Access"), `Other`. Shared by Tickets and Guides. |
| **Priority** | Urgency of a ticket: `Low`, `Medium`, `High`. |
| **Status** | Lifecycle stage of a ticket: `Open`, `InProgress` (displayed "In Progress"), `Resolved`, `Closed`. |
| **Transition** | A change from one Status to another. Only allowed transitions may occur. |
| **Active ticket** | A ticket whose status is Open, In Progress, or Resolved (i.e., not Closed). |
| **Troubleshooting Guide** | A read-only self-service article with step-by-step fixes for a common problem, tagged with a Category. |

---

## Domain model

### Ticket

| Field | Type | Set by | Rules |
|---|---|---|---|
| `Id` | int | System | Auto-assigned; displayed as "#42" |
| `Title` | string | Requester | Required, max 100 |
| `Description` | string | Requester | Required, max 2000; line breaks preserved on display |
| `RequesterName` | string | Requester | Required, max 100 |
| `RequesterEmail` | string | Requester | Required, max 200, valid email format |
| `Category` | enum | Requester | Required; no default — must be explicitly selected |
| `Priority` | enum | Requester | Required; defaults to Medium |
| `Status` | enum | System / status update | `Open` on creation |
| `CreatedAt` | DateTime (UTC) | System | Set on creation |
| `UpdatedAt` | DateTime (UTC) | System | Equals `CreatedAt` on creation; updated on each valid status change |

Enums are stored as readable strings in SQLite.

### TroubleshootingGuide

| Field | Type | Rules |
|---|---|---|
| `Id` | int | Auto-assigned |
| `Title` | string | Max 150 |
| `Category` | enum | Reuses the Ticket `Category` enum; stored as string |
| `Summary` | string | Max 300; shown on the list page |
| `Content` | string | Plain text (no HTML/Markdown); numbered steps separated by line breaks |

There are no lookup tables. Category, Priority, and Status are enums.

---

## Business rules

### Ticket creation
- Tickets are created only through `Ticket.Create(title, description, requesterName, requesterEmail, category, priority, utcNow)`.
- On creation: `Status = Open`, `CreatedAt = UpdatedAt = utcNow` (UTC).
- System-set fields (`Id`, `Status`, `CreatedAt`, `UpdatedAt`) can never be bound from form input. Submission uses a separate input model to prevent overposting.

### Status transitions
Enforced in the `Ticket` entity, not just the UI.

```
Open ──► InProgress ──► Resolved ──► Closed (final)
              ▲             │
              └─────────────┘  (reopen)
```

| From | Allowed to |
|---|---|
| Open | In Progress |
| In Progress | Resolved |
| Resolved | Closed, In Progress |
| Closed | *(none — final)* |

- `Ticket.GetAllowedTransitions(status)` returns the allowed target statuses.
- `Ticket.ChangeStatus(newStatus, utcNow)`:
  - Same status as current → no-op; `UpdatedAt` is **not** changed.
  - Allowed transition → sets `Status` and `UpdatedAt = utcNow` (UTC).
  - Any other transition (including skipping steps, e.g. Open → Resolved, or any change from Closed) → throws `InvalidOperationException` and leaves the ticket unchanged.
- The UI only offers allowed transitions. A tampered or otherwise invalid request is caught and shown as a validation message, never a crash.

### Seeding
- All seed data is fictional.
- **Guides:** 6 guides seeded via EF Core `HasData` (part of migrations):
  1. Reset your password (AccountAccess)
  2. Troubleshoot Wi-Fi connectivity (Network)
  3. Troubleshoot an unresponsive printer (Hardware)
  4. Troubleshoot Outlook not opening (Software)
  5. Troubleshoot a slow computer (Hardware)
  6. Troubleshoot application installation issues (Software)
- **Demo tickets:** 12 fictional tickets (fictional names, `@example.com` emails) covering every category, priority, and status, seeded at startup **only when the Tickets table is empty**. Existing tickets are never overwritten or duplicated on restart. (Not `HasData`, because timestamps are relative to "now".)

### Dates and times
- Stored in UTC; displayed in server local time, e.g. `Dec 2, 2026 3:45 PM`.

---

## User workflows

### Submit a ticket (`/Tickets/Create`)
1. Static link at the top of the form: "Check our troubleshooting guides first".
2. User enters Title, Description, Requester Name, Requester Email, Category (required selection), Priority (defaults to Medium).
3. Client-side and server-side validation (data annotations, agreed length limits, email format).
4. On failure: form redisplays with input preserved and per-field errors.
5. On success: ticket created via `Ticket.Create`, then POST-Redirect-GET to the new ticket's details page with the message "Ticket #N submitted successfully. Keep this number to track your request."

### View and track tickets (`/Tickets`)
- Shows all tickets, newest first.
- Filters: Status, Category. Search: title and requester name (case-insensitive, partial match). Search and filters combine.
- Filters live in the query string (e.g. `/Tickets?status=Open&category=Network&search=printer`) so they can be bookmarked and the Back button works.
- "Clear Filters" option.
- Columns: Id, Title, Requester Name, Category, Priority (colored badge), Status (colored badge), Created.
- Badge colors: Priority Low = secondary, Medium = warning, High = danger. Status Open = primary, In Progress = info, Resolved = success, Closed = dark. Badges always show their text label.
- Each row links to the ticket details page.
- Helpful message when no tickets match.

### View ticket details / update status (`/Tickets/Details/{id}`)
- Displays all 10 ticket fields (read-only) in a Bootstrap card.
- Status update form: dropdown of allowed transitions only, plus a Save button.
- On success: POST-Redirect-GET with the success message "Status updated to …".
- Invalid transition attempt: validation message displayed.
- Closed tickets: form hidden; message "This ticket is closed and can no longer be updated."
- "Back to Tickets" link.
- Nonexistent ticket → 404 with a helpful Not Found page.

### Troubleshooting guides (`/Guides`, `/Guides/Details/{id}`)
- List page with Category filter (query string), showing title, category, and summary.
- Detail page renders plain-text content with clearly formatted steps, plus a Back to Guides link.
- Nonexistent guide → 404 with a helpful Not Found page.

### Home (`/`)
- Core: simple home page with navigation to the core features.
- Stretch: replaced by the Dashboard (see below).

**Navigation:** Home · Submit Ticket · Tickets · Troubleshooting Guides. The template Privacy page is removed.

---

## Scope

### Core requirements
- Submit IT support tickets (with validation).
- Store tickets in SQLite via EF Core.
- View and track tickets (list with filters, search, badges).
- View individual ticket details.
- Update ticket status following the transition rules.
- Self-service troubleshooting guides (list with category filter, detail pages, 6 seeded guides).
- Seeded fictional demo data (12 tickets).
- MSTest coverage of status transitions and ticket creation defaults.

### Optional / stretch features
Implement only after all core functionality is complete.
- **Dashboard as the home page:**
  - Five count cards (Total, Open, In Progress, Resolved, Closed), each linking to the matching filtered ticket list.
  - Active ticket counts grouped by Category and by Priority (Bootstrap tables).
  - Five most recent tickets, linked to their details pages.
  - Quick actions: Submit a Ticket, View Tickets, Browse Guides.
  - Bootstrap only (no charting libraries); statistics calculated directly from the database.
- **Dynamic guide recommendations** on the ticket submission page based on the selected Category.

### Out of scope
- Authentication, authorization, user accounts, roles.
- Production deployment.
- Technician records or ticket assignment.
- Attachments.
- Comments, resolution notes, or status history.
- Editing or deleting tickets (other than status changes).
- Creating, editing, or deleting troubleshooting guides.
- Lookup tables for Category / Priority / Status.
- Pagination and clickable column sorting.
- Charts / charting libraries.
- Service layer, repository, or Unit of Work patterns.
- Email notifications.
- Automated tests for queries and UI (search, filtering, and pages are tested manually).

---

## Architecture

- Single Razor Pages web project `ITHelpDesk`, plus MSTest project `ITHelpDesk.Tests` referencing it; one solution file.
- `AppDbContext` is injected directly into PageModels via dependency injection. Queries live in the PageModel that uses them. Async EF Core operations are used where appropriate (see ADR 0002).
- Business rules (creation defaults, status transitions) live in the `Ticket` entity as pure C#, so they can be unit tested without a database. Time is passed in (`utcNow`) for deterministic tests.
- **Database:** SQLite; the connection string is in `appsettings.json` (`Data Source=helpdesk.db`).
- **Migrations:** EF Core migrations, tracked in Git and applied at startup with `Database.Migrate()`.
- **Git:** SQLite database files (`*.db`, `*.db-journal`, `*.db-wal`, `*.db-shm`) are excluded from Git.

## Testing

- **MSTest (automated):** every valid transition, invalid transitions (including step-skipping and any change from Closed), same-status no-op leaving `UpdatedAt` unchanged, `UpdatedAt` set on valid change, `GetAllowedTransitions` for each status, and creation defaults (Status Open, `CreatedAt` and `UpdatedAt` both equal the supplied UTC time).
- **Manual:** ticket submission and validation, persistence across restarts (no duplicate seed data), search and filtering, status updates through the UI, 404 handling, and troubleshooting guides.

## Decisions

- [Formal specification](docs/SPEC.md)
- [ADR 0001 — Shared access without authentication](docs/adr/0001-shared-access-without-authentication.md)
- [ADR 0002 — Direct DbContext access in Razor PageModels](docs/adr/0002-direct-dbcontext-in-pagemodels.md)
