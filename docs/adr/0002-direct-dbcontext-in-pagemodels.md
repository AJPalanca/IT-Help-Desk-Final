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
- Query behaviour (search, filters, dashboard statistics) is not covered by automated tests and is verified manually.
- **Revisit if:** query logic starts being duplicated across pages, or automated tests of queries become a requirement. At that point, extract a thin service layer (option B) for the affected area.
