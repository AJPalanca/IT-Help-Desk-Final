# IT Help Desk — User Guide

This guide explains how to use the IT Help Desk Ticket Management System: submitting support tickets, tracking them, updating their status, and using the self-service troubleshooting guides.

All names, email addresses, and tickets in this guide are fictional examples.

**Related documents:** [README](../README.md) · [Architecture](ARCHITECTURE.md) · [Specification](SPEC.md) · [Domain context](../CONTEXT.md)

---

## Contents

1. [Starting the application](#1-starting-the-application)
2. [Navigating the application](#2-navigating-the-application)
3. [Using the dashboard](#3-using-the-dashboard)
4. [Submitting a support ticket](#4-submitting-a-support-ticket)
5. [Viewing and tracking tickets](#5-viewing-and-tracking-tickets)
6. [Searching and filtering tickets](#6-searching-and-filtering-tickets)
7. [Viewing ticket details](#7-viewing-ticket-details)
8. [Updating ticket status](#8-updating-ticket-status)
9. [Reopening resolved tickets](#9-reopening-resolved-tickets)
10. [Closing tickets](#10-closing-tickets)
11. [Browsing and filtering troubleshooting guides](#11-browsing-and-filtering-troubleshooting-guides)
12. [Validation and error messages](#12-validation-and-error-messages)
13. [Quick reference](#13-quick-reference)

---

## 1. Starting the application

You need the .NET 10 SDK installed. From the repository root:

```bash
cd ITHelpDesk
dotnet run
```

When the terminal shows `Now listening on: http://localhost:5035`, open **<http://localhost:5035>** in your browser. Press `Ctrl+C` in the terminal to stop the application.

On the first run, the application creates its database automatically and fills it with 12 fictional demo tickets and 6 troubleshooting guides. Your tickets are saved in the database and are still there after you restart the application.

For full installation instructions, see the [README](../README.md#getting-started).

> **No sign-in.** The application has no user accounts or passwords. Everyone who opens it sees the same pages and can perform every action, including changing a ticket's status (see [ADR 0001](adr/0001-shared-access-without-authentication.md)).

## 2. Navigating the application

The navigation bar at the top of every page contains:

| Link | Goes to |
|---|---|
| **Home** | The IT Help Desk Dashboard (`/`) |
| **Submit Ticket** | The ticket submission form (`/Tickets/Create`) |
| **Tickets** | The list of all tickets (`/Tickets`) |
| **Troubleshooting Guides** | The guide library (`/Guides`) |

The **ITHelpDesk** name on the left also returns to the dashboard. On a narrow screen, such as a phone, the links are collapsed behind the menu button (☰) in the top-right corner.

## 3. Using the dashboard

The home page is the **IT Help Desk Dashboard**. It gives an overview of all tickets and quick access to the main tasks. The numbers are calculated from the database each time the page loads, so reload the page to see the latest figures.

### Quick actions

Three buttons at the top of the page:

- **Submit Ticket** opens the ticket form.
- **View Tickets** opens the ticket list.
- **Troubleshooting Guides** opens the guide library.

### Ticket summary cards

Five cards show ticket counts:

| Card | Shows | Opens |
|---|---|---|
| Total Tickets | Every ticket, in any status | The full ticket list |
| Open | Tickets waiting to be worked on | The list filtered to Open |
| In Progress | Tickets being worked on | The list filtered to In Progress |
| Resolved | Tickets that have been fixed but not yet closed | The list filtered to Resolved |
| Closed | Finished tickets | The list filtered to Closed |

Select any card to open the ticket list with that filter already applied. The number of tickets in the list matches the number on the card.

### Active tickets by Category and by Priority

Two tables break down the **active** tickets, meaning every ticket that is Open, In Progress, or Resolved (Closed tickets are not counted). Each row shows:

- the category or priority,
- the number of active tickets,
- a progress bar and a percentage showing that row's share of all active tickets.

Every category and priority is always listed, even when its count is 0.

### Recent tickets

The **Recent Tickets** table lists the five most recently created tickets, newest first, in any status. Select a ticket number or title to open it. Select **View all tickets** to open the full list.

If there are no tickets at all, the dashboard shows a message with links to submit the first ticket or browse the guides.

## 4. Submitting a support ticket

1. Select **Submit Ticket** in the navigation bar (or on the dashboard).
2. Before you fill in the form, consider the link **Check our troubleshooting guides first** at the top of the page. Many common problems can be fixed in a few minutes without a ticket.
3. Fill in the form:

   | Field | Required | Rules | Example |
   |---|---|---|---|
   | **Title** | Yes | Up to 100 characters | `Monitor flickering after lunch` |
   | **Description** | Yes | Up to 2,000 characters. Line breaks are kept. | `The second monitor flickers every few seconds. I have already reseated the cable.` |
   | **Requester Name** | Yes | Up to 100 characters | `Jordan Rivera` |
   | **Requester Email** | Yes | A valid email address, up to 200 characters | `jordan.rivera@example.com` |
   | **Category** | Yes | Choose one: Hardware, Software, Network, Account/Access, or Other. There is no default; you must choose. | `Hardware` |
   | **Priority** | Yes | Low, Medium, or High. Defaults to **Medium**. | `Medium` |

4. Select **Submit Ticket**.

If anything is missing or invalid, the form stays on screen with your entries kept and a red message under each field that needs fixing (see [§12](#12-validation-and-error-messages)).

When the ticket is saved, you are taken to its details page with a green message such as:

> Ticket #13 submitted successfully. Keep this number to track your request.

**Write down the ticket number.** Because there are no user accounts, the ticket number (or searching for your name) is how you find your ticket later.

Every new ticket starts with the status **Open**. Its **Created** and **Last Updated** times are set to the moment it was submitted.

Refreshing the confirmation page does **not** submit the ticket again.

## 5. Viewing and tracking tickets

Select **Tickets** in the navigation bar to open the ticket list. It shows every ticket, **newest first**, with these columns:

| Column | Meaning |
|---|---|
| Ticket ID | The ticket number, for example `#13` |
| Title | The short summary entered by the requester |
| Requester Name | Who submitted the ticket |
| Category | Hardware, Software, Network, Account/Access, or Other |
| Priority | A colored badge: **Low** (gray), **Medium** (yellow), **High** (red) |
| Status | A colored badge: **Open** (blue), **In Progress** (light blue), **Resolved** (green), **Closed** (dark gray) |
| Created | The date and time the ticket was submitted, in the server's local time, for example `Dec 3, 2026 2:15 PM` |

Every badge shows its name as text, so you do not need to rely on color.

Select a ticket's number or title to open its details page. A line above the table shows how many tickets are listed. On a narrow screen, scroll the table sideways to see all columns.

## 6. Searching and filtering tickets

The panel above the ticket list has three controls. You can use them on their own or together.

| Control | What it does |
|---|---|
| **Search** | Finds tickets whose **title** or **requester name** contains the text you type. Partial words work (`print` finds "Third-floor printer keeps jamming"). Upper and lower case do not matter for ordinary (unaccented) letters. |
| **Status** | Shows only tickets with the selected status, or **All Statuses**. |
| **Category** | Shows only tickets in the selected category, or **All Categories**. |

Select **Filter** to apply your choices. When several are set, a ticket must match **all** of them.

**Example:** to find open network problems reported by someone named Rivera, type `rivera` in Search, choose **Open** for Status and **Network** for Category, then select **Filter**.

- Select **Clear Filters** to return to the full list.
- If nothing matches, the page shows "No tickets match your filters." with a link to clear them.
- Your search and filters appear in the page address, for example `/Tickets?search=rivera&status=Open&category=Network`. You can bookmark this address or share it, and the browser **Back** button returns to previous results.

> **Search tip for accented letters.** For names or titles with accented letters, type the accented letter exactly as it was entered, or search for an unaccented part of the word. For example, `Élodie` or `lodie` finds a ticket from "Élodie", but `élodie` (with a lower-case `é`) does not. This is a known limitation of the SQLite database.

## 7. Viewing ticket details

Open a ticket from the ticket list, the dashboard, or directly at `/Tickets/Details/{number}` (for example `/Tickets/Details/13`).

The details card shows all of the ticket's information:

- Ticket ID and Title
- Status and Priority (as badges)
- Category
- Requester Name and Requester Email
- **Created:** when the ticket was submitted
- **Last Updated:** when its status last changed
- Description, with its original line breaks

Below the card is the **Update Status** section (see [§8](#8-updating-ticket-status)). At the bottom are **Back to Tickets** and **Submit another ticket** buttons.

If you open a ticket number that does not exist, you see a **Page not found** page with links back to the tickets, the guides, and the home page.

Ticket details cannot be edited, and tickets cannot be deleted. Only the status can change.

## 8. Updating ticket status

Any user can update a ticket's status. This is normally done by the IT technician working on the ticket.

1. Open the ticket's details page.
2. In **Update Status**, check the **Current status** badge.
3. Open the **New status** dropdown. It lists **only** the statuses the ticket is allowed to move to next.
4. Choose a status and select **Save Status**.

On success, the page reloads with a green message, for example **"Status updated to In Progress."**, and the **Last Updated** time changes. Refreshing the page afterwards does not repeat the update.

### Allowed status transitions

Tickets follow a fixed lifecycle:

```text
Open ──► In Progress ──► Resolved ──► Closed (final)
              ▲               │
              └───────────────┘  (reopen)
```

| Current status | Can move to | Typical meaning |
|---|---|---|
| **Open** | In Progress | A technician has started working on the ticket. |
| **In Progress** | Resolved | The problem has been fixed. |
| **Resolved** | Closed, or In Progress | Closed: the requester confirmed the fix. In Progress: the problem came back or was not fully fixed (reopen). |
| **Closed** | *(nothing)* | The ticket is finished and can no longer change. |

Rules to remember:

- Steps cannot be skipped. For example, an Open ticket cannot go straight to Resolved or Closed.
- Tickets cannot move backwards except for reopening (Resolved → In Progress). For example, an In Progress ticket cannot go back to Open.
- **Closed is final.** A closed ticket can never be reopened.

These rules are enforced by the application itself, not only by the dropdown, so they cannot be bypassed.

## 9. Reopening resolved tickets

If a resolved problem returns, or the fix did not work:

1. Open the ticket. Its current status must be **Resolved**.
2. In **New status**, choose **In Progress**.
3. Select **Save Status**.

The ticket returns to **In Progress** with the message "Status updated to In Progress." It can then be resolved again later.

Only **Resolved** tickets can be reopened. A **Closed** ticket cannot be reopened. If a problem returns after a ticket was closed, [submit a new ticket](#4-submitting-a-support-ticket) and mention the old ticket number in the description.

## 10. Closing tickets

Close a ticket when the fix is confirmed and no more work is needed:

1. Open the ticket. Its current status must be **Resolved**.
2. In **New status**, choose **Closed**.
3. Select **Save Status**.

The message "Status updated to Closed." appears. From then on, the Update Status section no longer shows a form. Instead it shows:

> This ticket is closed and can no longer be updated.

Only Resolved tickets can be closed. Closing cannot be undone.

## 11. Browsing and filtering troubleshooting guides

Select **Troubleshooting Guides** in the navigation bar. The guides are read-only articles with step-by-step fixes for common problems:

| Guide | Category |
|---|---|
| Reset Your Password | Account/Access |
| Troubleshoot Wi-Fi Connectivity | Network |
| Troubleshoot Printer Problems | Hardware |
| Fix Outlook Not Opening | Software |
| Troubleshoot a Slow Computer | Hardware |
| Install an Application | Software |

Each guide card shows its category, title, and a short summary.

### Filtering by category

1. Choose a category from the **Category** dropdown.
2. Select **Filter**. Only guides in that category are shown, for example `/Guides?category=Hardware` shows the two hardware guides.
3. Select **Clear Filters** to show all guides again.

If a category has no guides (for example, **Other**), the page says so and offers a link to submit a ticket.

### Reading a guide

Select **View Guide** on a card. The guide page shows the title, a category badge, a summary, and numbered **Steps**. Select the category badge to see other guides in the same category.

If the steps do not fix your problem, use the **Submit a Ticket** button at the bottom of the guide, and mention which steps you have already tried. Select **Back to Guides** (or the **Troubleshooting Guides** link at the top) to return to the list.

Guides cannot be created, edited, or deleted in the application.

## 12. Validation and error messages

### Ticket form messages

Messages appear in red under the field they relate to. Your browser checks the form when you select **Submit Ticket** and updates the messages as you correct each field. The server checks every field again when the form is submitted, so the rules apply even if your browser has JavaScript turned off.

| Message | Cause | How to fix it |
|---|---|---|
| Please enter a title. | Title is empty | Enter a short summary. |
| Title must be 100 characters or fewer. | Title is too long | Shorten the title. |
| Please describe the problem. | Description is empty | Describe what happened. |
| Description must be 2000 characters or fewer. | Description is too long | Shorten the description. Each line break counts as one character. |
| Please enter your name. | Requester Name is empty | Enter your name. |
| Name must be 100 characters or fewer. | Name is too long | Shorten the name. |
| Please enter your email address. | Requester Email is empty | Enter your email. |
| Please enter a valid email address. | The email is not in a valid format | Use a format such as `name@example.com`. |
| Email must be 200 characters or fewer. | Email is too long | Shorten the email. |
| Please select a category. | No category chosen | Choose a category from the list. |

When the form is redisplayed with errors, everything you typed is kept, and no ticket is created.

### Status update messages

| Message | Meaning |
|---|---|
| Status updated to *Status*. (green) | The change was saved. |
| This ticket is closed and can no longer be updated. (gray) | The ticket is Closed, so the form is hidden. |
| Please select a valid new status. (red) | No status, or an unrecognized status, was submitted. Choose one from the dropdown. If you submit without choosing, your browser may also ask you to select an item first. |
| A ticket that is *X* cannot be moved to *Y*. Choose one of the statuses offered. (red) | The requested change is not an allowed transition. This normally only happens if the page was out of date (for example, another person changed the ticket after you opened it). Reload the page and choose again. |
| This ticket is closed, so its status cannot be changed. (red) | A change was attempted on a ticket that had already been closed. |
| The ticket is already *X*. No changes were made. (blue) | The status submitted was the same as the current status. Nothing was saved. |

When a status change is rejected, the ticket is left unchanged.

### Page and error messages

| Page | When it appears |
|---|---|
| **Page not found** (404) | The ticket number, guide number, or page address does not exist. Check the number or use the buttons to return to Tickets, Troubleshooting Guides, or Home. |
| **Something went wrong** | An unexpected error occurred. Try again. The page may show a Request ID, which helps identify the problem in the application log. No technical details are shown. |

> When the application is run with `dotnet run` (the Development environment), an unexpected error shows the ASP.NET Core developer error page with technical details instead of the friendly "Something went wrong" page. This is standard behavior for local development.

## 13. Quick reference

| I want to… | Go to |
|---|---|
| See an overview of all tickets | **Home** (dashboard) |
| Report a new problem | **Submit Ticket** |
| Find my ticket | **Tickets**, then search for your name or open `/Tickets/Details/{number}` |
| See only open tickets | **Tickets** → Status **Open** → **Filter**, or select the **Open** card on the dashboard |
| Start working on a ticket | Ticket details → New status **In Progress** → **Save Status** |
| Mark a ticket as fixed | In Progress ticket → **Resolved** |
| Reopen a fixed ticket | Resolved ticket → **In Progress** |
| Finish a ticket | Resolved ticket → **Closed** |
| Try to fix a problem myself | **Troubleshooting Guides** |
