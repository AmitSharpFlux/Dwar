# Helpdesk (complaints and service requests)

## Who does what

| Who | Where | Can |
|---|---|---|
| Resident (approved flat) | Android app → Home → "Helpdesk · complaints" | Raise a ticket for their flat or a common area (category, title, details, urgent, up to 5 photos/PDFs); see every ticket of their flat; reply; cancel an open ticket they raised; confirm the fix; reopen within 7 days of it being resolved; rate 1–5 |
| `HELPDESK_VIEW` | Web → Helpdesk | See all tickets of the community (read only) |
| `HELPDESK_MANAGE` | Web → Helpdesk | Everything: raise tickets for any flat or common area, assign staff, change status and priority, reply, internal notes |
| `HELPDESK_WORK` (maintenance staff) | Web → Helpdesk | See the tickets assigned to them; reply, internal notes, move them to In progress / On hold / Resolved |

Permissions are checked per community from the user's role in that community (Organization → Memberships).
All three are granted to Admin. Demo: `manager@demo.local` has all three, `technician@demo.local` (role
"Maintenance Staff") has `HELPDESK_WORK`; password `Demo@12345`.

## Ticket life

`OPEN → IN_PROGRESS ⇄ ON_HOLD → RESOLVED → CLOSED` (and `CANCELLED`).

- Assigning does not change the status; staff move it to In progress when they start.
- On hold and Cancel need a note for the resident.
- Resolved: the resident confirms (→ Closed), reopens within 7 days (→ In progress, or Open if nobody is assigned),
  or does nothing and it closes automatically after 7 days. Rating a resolved ticket also closes it.
- Target time to resolve, counted from when it was raised or reopened: urgent 4 h, high 24 h, normal 3 days,
  low 7 days. Open tickets past it show as **Overdue**. Residents can only mark a ticket urgent or normal.

## Notifications (in-app + push, in each user's language)

| Event | Who is told |
|---|---|
| New ticket | Managers (`HELPDESK_MANAGE`) |
| Assigned | The assignee; residents of the flat ("A staff member is looking into it") |
| Status change, public reply | Residents of the flat and whoever raised it |
| Resolved | Same, plus an email to the resident who raised it |
| Resident reply, reopen, cancel | The assignee, or the managers while unassigned |
| Rating | The assignee |

Residents never see internal notes or staff email addresses (staff appear as "Society staff").

## API

Staff: `/api/resident/helpdesk/` — `summary`, `tickets` (filters: status incl. `ACTIVE`, category, priority,
assigned = `me` / `unassigned` / user id, overdueOnly, search), `tickets/{id}`, `tickets` (POST),
`tickets/{id}/assign | status | priority | comments`, `staff`, `options`. All take `organizationId` and `communityId`.

Residents: `/api/resident/me/helpdesk/tickets` (GET, POST), `tickets/{id}`, `tickets/{id}/comments | cancel |
confirm | reopen | rate`.

Attachments: upload with `POST /api/resident/files` (`purpose=HELPDESK_ATTACHMENT`, images or PDF), then pass the
ids in `attachmentFileIds`.
