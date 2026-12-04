# ADR 0002: Direct DbContext access in Razor PageModels

**Status:** Accepted
**Date:** 2026-12-02

## Context

The app has about seven pages with simple queries: filtering and search, lookups by id, and grouped counts for the optional dashboard. It has one significant business rule, the ticket status transition rules.

Options considered:
- **A.** Inject `AppDbContext` directly into PageModels, and keep business rules on the entity.
- **B.** A thin service layer (`TicketService`, `GuideService`) between the pages and the DbContext.
- **C.** Repository + Unit of Work + services.

## Decision

Use **A**.
- `AppDbContext` is registered with dependency injection and injected into PageModels.
- Each query lives in the PageModel that uses it, using async EF Core operations where appropriate.
- Ticket business rules live on the `Ticket` entity: `Ticket.Create(...)`, `ChangeStatus(newStatus, utcNow)` and `GetAllowedTransitions(status)`. They are pure C# with no database dependency.
- No service, repository, or Unit of Work layers. EF Core's `DbContext` already provides the repository and unit-of-work behaviour.

## Consequences

- Fewer files and less indirection. Each page is easy to read on its own.
- The important logic, the status transitions and creation defaults, is unit tested with MSTest without a database.
- Query behaviour (search, filters, status updates, guides, dashboard statistics) is covered by automated MSTest tests that construct the PageModels directly with an `AppDbContext` on an isolated in-memory SQLite database with the migrations applied. No service layer is needed to test it (see *Update 2026-12-03*).
- Rendered UI, navigation, and responsive layout are not covered by automated tests. They are verified manually in a browser and with ad hoc HTTP verification scripts against a copy of the database.
- **Revisit if:** query logic starts being duplicated across pages, or a query becomes hard to test through its PageModel. At that point, extract a thin service layer (option B) for the affected area.

## Update 2026-12-03

The decision is unchanged. This update records how it played out in the implementation.

- **Testing queries did not require a service layer.** The original consequences expected query behaviour to be tested only manually, and listed "automated tests of queries" as a reason to revisit. In practice, because each PageModel takes `AppDbContext` through its constructor, tests create the PageModel with a context on an in-memory SQLite database, call its handler (e.g. `OnGetAsync`), and check the results. Ticket filtering and search, status updates, troubleshooting guides, and dashboard statistics are tested this way. Testing alone is therefore no longer a reason to extract option B.
- **The dashboard follows the decision.** The home PageModel (`Pages/Index.cshtml.cs`) injects `AppDbContext` and calculates live statistics with two asynchronous, read-only (`AsNoTracking`) queries: one grouped count by Status, Category, and Priority, and one for the five most recent tickets. No service or repository was added.
- **Limit:** these tests exercise PageModels and data, not rendered HTML or browser behaviour. There are no automated browser UI tests.
