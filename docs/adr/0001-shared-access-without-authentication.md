# ADR 0001: Shared access without authentication

**Status:** Accepted
**Date:** 2026-12-02

## Context

The system has two natural roles: requesters, who submit and track tickets, and technicians, who update ticket status. Authentication and production deployment are out of scope. The app runs locally with fictional data.

Options considered:
- **A.** One shared view. Every page is available to everyone.
- **B.** A role switcher stored in a cookie that shows or hides technician controls.
- **C.** A fake login where the user picks a fictional user from a list.

## Decision

Use **A**. Every page and action is available to anyone. Navigation is grouped by purpose (Submit Ticket, Tickets, Troubleshooting Guides), not by role. The requester's name and email are stored as plain-text fields on each ticket. There is no Users table.

## Consequences

- No identity, session, or role logic, so there is less code and less state to test.
- Anyone can change any ticket's status. This is acceptable for a local demo with fictional data.
- Nothing ties a "My tickets" view to a requester. Requesters find their tickets by searching on their name, or through the ticket number shown after submission.
- **Future path:** if authentication is added, introduce ASP.NET Core Identity, replace `RequesterName` and `RequesterEmail` with a foreign key to the user, and add role-based authorization on status updates.
