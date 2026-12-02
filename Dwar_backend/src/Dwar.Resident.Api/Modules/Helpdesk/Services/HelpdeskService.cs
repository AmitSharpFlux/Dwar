using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Email;
using Dwar.Resident.Api.Modules.Files.Entities;
using Dwar.Resident.Api.Modules.Gate.Services;
using Dwar.Resident.Api.Modules.Helpdesk.Dtos;
using Dwar.Resident.Api.Modules.Helpdesk.Entities;
using Dwar.Resident.Api.Modules.Notifications.Services;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Helpdesk.Services;

/// <summary>
/// Helpdesk tickets. Residents raise and follow tickets for the flats they live in; community staff see and work
/// them according to their role in the community:
/// HELPDESK_VIEW sees all tickets, HELPDESK_MANAGE also assigns and changes anything, HELPDESK_WORK works the tickets
/// assigned to them. Every step adds a timeline entry and tells the other side (in-app + push, in their language).
/// </summary>
public sealed class HelpdeskService(
    ResidentDbContext db,
    IExternalDirectory external,
    GateSupport support,
    NotificationTexts? texts = null,
    EmailOptions? emailOptions = null
)
{
    /// <summary>Residents can reopen a resolved ticket for this long; after it, resolved tickets close automatically.</summary>
    public static readonly TimeSpan ReopenWindow = TimeSpan.FromDays(7);

    public const int MaxAttachments = 5;
    private const string NoAccess = "Community not found or outside your scope.";
    private const string NotFound = "Ticket not found.";

    private sealed record Staff(Guid User, bool View, bool Manage, bool Work)
    {
        public bool SeesAll => View || Manage;

        public bool CanSee(HelpdeskTicket t) => SeesAll || Work && t.AssignedTo == User;

        public bool Works(HelpdeskTicket t) => Manage || Work && t.AssignedTo == User;
    }

    // =====================================================================================
    // Staff (web admin, community scoped)
    // =====================================================================================

    private async Task<Staff?> StaffAsync(Guid o, Guid c, Guid user, CancellationToken ct)
    {
        var manage = await external.CommunityPermissionAsync(c, PermissionCodes.HelpdeskManage, ct);
        var view = manage || await external.CommunityPermissionAsync(c, PermissionCodes.HelpdeskView, ct);
        var work = await external.CommunityPermissionAsync(c, PermissionCodes.HelpdeskWork, ct);
        if (!(manage || view || work))
            return null;
        // The community must belong to the organization in the request.
        var belongs =
            await db.Units.AnyAsync(x => x.CommunityId == c && x.OrganizationId == o, ct)
            || await db.Buildings.AnyAsync(x => x.CommunityId == c && x.OrganizationId == o, ct)
            || await db.HelpdeskTickets.AnyAsync(x => x.CommunityId == c && x.OrganizationId == o, ct);
        return belongs ? new Staff(user, view, manage, work) : null;
    }

    public async Task<GateResult<HelpdeskSummaryDto>> SummaryAsync(Guid o, Guid c, Guid user, CancellationToken ct)
    {
        var staff = await StaffAsync(o, c, user, ct);
        if (staff is null)
            return GateResult<HelpdeskSummaryDto>.Fail(GateError.NotFound, NoAccess);
        var now = support.Now;
        var q = VisibleTo(staff, db.HelpdeskTickets.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive));
        var since = now.AddDays(-30);
        var resolved = await q.Where(x => x.ResolvedAt != null && x.ResolvedAt >= since)
            .Select(x => new { x.CreatedAt, ResolvedAt = x.ResolvedAt!.Value })
            .ToListAsync(ct);
        var ratings = await q.Where(x => x.Rating != null && x.LastActivityAt >= since).Select(x => x.Rating!.Value).ToListAsync(ct);
        return GateResult<HelpdeskSummaryDto>.Success(
            new(
                await q.CountAsync(x => x.Status == TicketStatuses.Open, ct),
                await q.CountAsync(x => x.Status == TicketStatuses.InProgress, ct),
                await q.CountAsync(x => x.Status == TicketStatuses.OnHold, ct),
                await q.CountAsync(x => TicketStatuses.Active.Contains(x.Status) && x.DueAt < now, ct),
                await q.CountAsync(x => TicketStatuses.Active.Contains(x.Status) && x.AssignedTo == null, ct),
                resolved.Count,
                ratings.Count == 0 ? null : Math.Round(ratings.Average(), 1),
                resolved.Count == 0 ? null : Math.Round(resolved.Average(x => (x.ResolvedAt - x.CreatedAt).TotalHours), 1)
            )
        );
    }

    public async Task<GateResult<PagedResult<TicketDto>>> ListAsync(Guid o, Guid c, TicketFilter f, Guid user, CancellationToken ct)
    {
        var staff = await StaffAsync(o, c, user, ct);
        if (staff is null)
            return GateResult<PagedResult<TicketDto>>.Fail(GateError.NotFound, NoAccess);
        var now = support.Now;
        var q = VisibleTo(staff, db.HelpdeskTickets.AsNoTracking().Where(x => x.OrganizationId == o && x.CommunityId == c && x.IsActive));
        if (GateSupport.Clean(f.Status)?.ToUpperInvariant() is { } status)
            q = status == "ACTIVE" ? q.Where(x => TicketStatuses.Active.Contains(x.Status)) : q.Where(x => x.Status == status);
        if (GateSupport.Clean(f.Category)?.ToUpperInvariant() is { } category)
            q = q.Where(x => x.Category == category);
        if (GateSupport.Clean(f.Priority)?.ToUpperInvariant() is { } priority)
            q = q.Where(x => x.Priority == priority);
        switch (GateSupport.Clean(f.Assigned)?.ToLowerInvariant())
        {
            case "me":
                q = q.Where(x => x.AssignedTo == user);
                break;
            case "unassigned":
                q = q.Where(x => x.AssignedTo == null);
                break;
            case { } id when Guid.TryParse(id, out var assignee):
                q = q.Where(x => x.AssignedTo == assignee);
                break;
        }
        if (f.OverdueOnly)
            q = q.Where(x => TicketStatuses.Active.Contains(x.Status) && x.DueAt < now);
        if (GateSupport.Clean(f.Search) is { } search)
        {
            var text = search.TrimStart('#');
            var number = int.TryParse(text, out var n) ? n : -1;
            var upper = text.ToUpperInvariant();
            var units = db.Units.Where(u => u.CommunityId == c && u.UnitNumber.ToUpper().Contains(upper)).Select(u => u.Id);
            q = q.Where(x =>
                x.Number == number || x.Title.ToUpper().Contains(upper) || x.RaisedByName.ToUpper().Contains(upper) || units.Contains(x.UnitId!.Value)
            );
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => TicketStatuses.Active.Contains(x.Status))
            .ThenByDescending(x => x.Priority == TicketPriorities.Urgent)
            .ThenByDescending(x => x.LastActivityAt)
            .Skip((f.Page - 1) * f.PageSize)
            .Take(f.PageSize)
            .ToListAsync(ct);
        return GateResult<PagedResult<TicketDto>>.Success(
            new()
            {
                Items = await MapAsync(rows, ct),
                TotalCount = total,
                Page = f.Page,
                PageSize = f.PageSize,
            }
        );
    }

    public async Task<GateResult<TicketDetailDto>> StaffDetailAsync(Guid id, Guid o, Guid c, Guid user, CancellationToken ct)
    {
        var (staff, ticket, error) = await StaffTicketAsync(id, o, c, user, ct);
        return error ?? GateResult<TicketDetailDto>.Success(await DetailAsync(ticket!, staff, null, ct));
    }

    public async Task<GateResult<TicketDetailDto>> StaffCreateAsync(StaffTicketRequest r, Guid user, CancellationToken ct)
    {
        var o = r.OrganizationId!.Value;
        var c = r.CommunityId!.Value;
        var staff = await StaffAsync(o, c, user, ct);
        if (staff is null || !staff.Manage)
            return GateResult<TicketDetailDto>.Fail(GateError.NotFound, NoAccess);
        if (r.UnitId is null && !r.IsCommonArea)
            return GateResult<TicketDetailDto>.Fail(GateError.Invalid, "Choose the flat, or mark the ticket as a common area.");
        if (
            r.UnitId is { } unitId
            && !await db.Units.AnyAsync(x => x.Id == unitId && x.OrganizationId == o && x.CommunityId == c && x.IsActive, ct)
        )
            return GateResult<TicketDetailDto>.Fail(GateError.NotFound, "Flat not found in this community.");
        var name = (await external.UserEmailsAsync([user], ct) ?? []).GetValueOrDefault(user) ?? "Staff";
        var result = await CreateAsync(
            o,
            c,
            r.UnitId,
            r.IsCommonArea,
            r.Category,
            r.Title,
            r.Description,
            r.Priority,
            r.AttachmentFileIds,
            user,
            name,
            true,
            ct
        );
        return result.Ok ? GateResult<TicketDetailDto>.Success(await DetailAsync(result.Value!, staff, null, ct), result.Message) : Fail(result);
    }

    public async Task<GateResult<TicketDetailDto>> AssignAsync(Guid id, AssignRequest r, Guid user, CancellationToken ct)
    {
        var (staff, ticket, error) = await StaffTicketAsync(id, r.OrganizationId!.Value, r.CommunityId!.Value, user, ct, track: true);
        if (error is not null)
            return error;
        if (!staff!.Manage)
            return GateResult<TicketDetailDto>.Fail(GateError.Invalid, "You can't assign tickets.");
        if (!TicketStatuses.Active.Contains(ticket!.Status))
            return GateResult<TicketDetailDto>.Fail(GateError.Conflict, "This ticket is no longer open.");
        string? assigneeName = null;
        if (r.AssigneeUserId is { } assignee)
        {
            var staffIds = await external.CommunityMembersAsync(ticket.CommunityId, PermissionCodes.HelpdeskWork, ct) ?? [];
            var managers = await external.CommunityMembersAsync(ticket.CommunityId, PermissionCodes.HelpdeskManage, ct) ?? [];
            if (!staffIds.Contains(assignee) && !managers.Contains(assignee))
                return GateResult<TicketDetailDto>.Fail(GateError.Invalid, "This person is not helpdesk staff in this community.");
            assigneeName = (await external.UserEmailsAsync([assignee], ct) ?? []).GetValueOrDefault(assignee) ?? "Staff";
        }
        if (ticket.AssignedTo == r.AssigneeUserId)
            return GateResult<TicketDetailDto>.Success(await DetailAsync(ticket, staff, null, ct));
        var now = support.Now;
        var actorName = await StaffNameAsync(user, ct);
        var from = ticket.AssignedToName;
        ticket.AssignedTo = r.AssigneeUserId;
        ticket.AssignedToName = assigneeName;
        ticket.AssignedAt = r.AssigneeUserId is null ? null : now;
        Touch(ticket, user);
        AddUpdate(ticket, UpdateKinds.Assigned, user, actorName, true, null, from, assigneeName, internalNote: false);
        if (r.AssigneeUserId is { } to && to != user)
            Notify(ticket, [to], user, "HELPDESK_ASSIGNED", "Complaint #{{number}} assigned to you", "{{flat}}: {{title}}", await ArgsAsync(ticket, ct));
        if (r.AssigneeUserId is not null)
            Notify(
                ticket,
                await ResidentRecipientsAsync(ticket, ct),
                user,
                "HELPDESK_ASSIGNED_RESIDENT",
                "Complaint #{{number}} assigned",
                "A staff member is looking into: {{title}}",
                await ArgsAsync(ticket, ct)
            );
        await SaveAsync(ct);
        return GateResult<TicketDetailDto>.Success(
            await DetailAsync(ticket, staff, null, ct),
            r.AssigneeUserId is null ? "Ticket unassigned." : "Ticket assigned."
        );
    }

    public async Task<GateResult<TicketDetailDto>> StaffStatusAsync(Guid id, StatusRequest r, Guid user, CancellationToken ct)
    {
        var (staff, ticket, error) = await StaffTicketAsync(id, r.OrganizationId!.Value, r.CommunityId!.Value, user, ct, track: true);
        if (error is not null)
            return error;
        var next = r.Status.Trim().ToUpperInvariant();
        if (!NextStatuses(ticket!, staff!).Contains(next))
            return GateResult<TicketDetailDto>.Fail(GateError.Invalid, "This status change is not allowed.");
        var note = GateSupport.Clean(r.Note);
        if (next is TicketStatuses.OnHold or TicketStatuses.Cancelled && note is null)
            return GateResult<TicketDetailDto>.Fail(GateError.Invalid, "Add a note for the resident explaining why.");
        await ChangeStatusAsync(ticket!, next, user, await StaffNameAsync(user, ct), true, note, ct);
        await SaveAsync(ct);
        return GateResult<TicketDetailDto>.Success(await DetailAsync(ticket!, staff, null, ct), "Status updated.");
    }

    public async Task<GateResult<TicketDetailDto>> PriorityAsync(Guid id, PriorityRequest r, Guid user, CancellationToken ct)
    {
        var (staff, ticket, error) = await StaffTicketAsync(id, r.OrganizationId!.Value, r.CommunityId!.Value, user, ct, track: true);
        if (error is not null)
            return error;
        var priority = r.Priority.Trim().ToUpperInvariant();
        if (!staff!.Manage || !TicketStatuses.Active.Contains(ticket!.Status))
            return GateResult<TicketDetailDto>.Fail(GateError.Invalid, "You can't change the priority of this ticket.");
        if (!TicketPriorities.All.Contains(priority))
            return GateResult<TicketDetailDto>.Fail(GateError.Invalid, "Choose a valid priority.");
        if (priority != ticket.Priority)
        {
            AddUpdate(ticket, UpdateKinds.Priority, user, await StaffNameAsync(user, ct), true, null, ticket.Priority, priority, internalNote: true);
            ticket.Priority = priority;
            // The target is counted again from when the ticket was raised (or last reopened).
            ticket.DueAt = (ticket.ReopenCount > 0 ? ticket.LastActivityAt : ticket.CreatedAt) + TicketPriorities.Target(priority);
            Touch(ticket, user);
            await SaveAsync(ct);
        }
        return GateResult<TicketDetailDto>.Success(await DetailAsync(ticket, staff, null, ct), "Priority updated.");
    }

    public async Task<GateResult<TicketDetailDto>> StaffCommentAsync(Guid id, StaffCommentRequest r, Guid user, CancellationToken ct)
    {
        var (staff, ticket, error) = await StaffTicketAsync(id, r.OrganizationId!.Value, r.CommunityId!.Value, user, ct, track: true);
        if (error is not null)
            return error;
        if (!staff!.Works(ticket!) || ticket!.Status == TicketStatuses.Cancelled)
            return GateResult<TicketDetailDto>.Fail(GateError.Invalid, "You can't reply on this ticket.");
        var update = AddUpdate(ticket, UpdateKinds.Comment, user, await StaffNameAsync(user, ct), true, r.Body.Trim(), null, null, r.Internal);
        if (await AttachAsync(r.AttachmentFileIds, user, update.Id, ct) is { } attachError)
            return GateResult<TicketDetailDto>.Fail(GateError.Invalid, attachError);
        Touch(ticket, user);
        if (!r.Internal)
            Notify(
                ticket,
                await ResidentRecipientsAsync(ticket, ct),
                user,
                "HELPDESK_REPLY",
                "New reply on complaint #{{number}}",
                "{{title}}",
                await ArgsAsync(ticket, ct)
            );
        await SaveAsync(ct);
        return GateResult<TicketDetailDto>.Success(await DetailAsync(ticket, staff, null, ct), r.Internal ? "Note added." : "Reply sent.");
    }

    /// <summary>Staff of the community who can be assigned tickets.</summary>
    public async Task<GateResult<IReadOnlyCollection<StaffMemberDto>>> StaffMembersAsync(Guid o, Guid c, Guid user, CancellationToken ct)
    {
        var staff = await StaffAsync(o, c, user, ct);
        if (staff is null || !staff.Manage)
            return GateResult<IReadOnlyCollection<StaffMemberDto>>.Fail(GateError.NotFound, NoAccess);
        var ids = (await external.CommunityMembersAsync(c, PermissionCodes.HelpdeskWork, ct) ?? [])
            .Concat(await external.CommunityMembersAsync(c, PermissionCodes.HelpdeskManage, ct) ?? [])
            .Distinct()
            .ToArray();
        var emails = await external.UserEmailsAsync(ids, ct) ?? [];
        return GateResult<IReadOnlyCollection<StaffMemberDto>>.Success(
            ids.Select(x => new StaffMemberDto(x, emails.GetValueOrDefault(x) ?? x.ToString())).OrderBy(x => x.Label).ToArray()
        );
    }

    // =====================================================================================
    // Residents (/me): tickets of the flats they live in, plus any ticket they raised
    // =====================================================================================

    public async Task<PagedResult<TicketDto>> MyTicketsAsync(Guid user, bool activeOnly, int page, int pageSize, CancellationToken ct)
    {
        var units = (await support.MyUnitsAsync(user, ct)).Select(x => x.UnitId).ToArray();
        var q = db.HelpdeskTickets.AsNoTracking().Where(x => x.IsActive && (x.RaisedBy == user || x.UnitId != null && units.Contains(x.UnitId.Value)));
        if (activeOnly)
            q = q.Where(x => TicketStatuses.Active.Contains(x.Status) || x.Status == TicketStatuses.Resolved);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.LastActivityAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new()
        {
            Items = await MapAsync(rows, ct),
            TotalCount = total,
            Page = page,
            PageSize = pageSize,
        };
    }

    public async Task<GateResult<TicketDetailDto>> MyCreateAsync(MyTicketRequest r, Guid user, CancellationToken ct)
    {
        var unit = (await support.MyUnitsAsync(user, ct)).FirstOrDefault(x => x.UnitId == r.UnitId);
        if (unit is null)
            return GateResult<TicketDetailDto>.Fail(GateError.NotFound, "You can raise tickets only for a flat you live in.");
        var since = support.Now.AddDays(-1);
        if (await db.HelpdeskTickets.CountAsync(x => x.RaisedBy == user && x.CreatedAt > since, ct) >= 10)
            return GateResult<TicketDetailDto>.Fail(GateError.Invalid, "You have raised many tickets today. Try again tomorrow.");
        var result = await CreateAsync(
            unit.OrganizationId,
            unit.CommunityId,
            unit.UnitId,
            r.IsCommonArea,
            r.Category,
            r.Title,
            r.Description,
            r.Urgent ? TicketPriorities.Urgent : TicketPriorities.Normal,
            r.AttachmentFileIds,
            user,
            await ResidentNameAsync(user, ct),
            false,
            ct
        );
        return result.Ok ? GateResult<TicketDetailDto>.Success(await DetailAsync(result.Value!, null, user, ct), result.Message) : Fail(result);
    }

    public async Task<GateResult<TicketDetailDto>> MyDetailAsync(Guid id, Guid user, CancellationToken ct)
    {
        var ticket = await MyTicketAsync(id, user, false, ct);
        return ticket is null
            ? GateResult<TicketDetailDto>.Fail(GateError.NotFound, NotFound)
            : GateResult<TicketDetailDto>.Success(await DetailAsync(ticket, null, user, ct));
    }

    public async Task<GateResult<TicketDetailDto>> MyCommentAsync(Guid id, CommentRequest r, Guid user, CancellationToken ct)
    {
        var ticket = await MyTicketAsync(id, user, true, ct);
        if (ticket is null)
            return GateResult<TicketDetailDto>.Fail(GateError.NotFound, NotFound);
        if (ticket.Status is TicketStatuses.Cancelled or TicketStatuses.Closed)
            return GateResult<TicketDetailDto>.Fail(GateError.Conflict, "This ticket is closed. Reopen it or raise a new one.");
        var update = AddUpdate(ticket, UpdateKinds.Comment, user, await ResidentNameAsync(user, ct), false, r.Body.Trim(), null, null, false);
        if (await AttachAsync(r.AttachmentFileIds, user, update.Id, ct) is { } attachError)
            return GateResult<TicketDetailDto>.Fail(GateError.Invalid, attachError);
        Touch(ticket, user);
        Notify(
            ticket,
            await StaffRecipientsAsync(ticket, ct),
            user,
            "HELPDESK_RESIDENT_REPLY",
            "Resident replied on complaint #{{number}}",
            "{{title}}",
            await ArgsAsync(ticket, ct)
        );
        await SaveAsync(ct);
        return GateResult<TicketDetailDto>.Success(await DetailAsync(ticket, null, user, ct), "Reply sent.");
    }

    public Task<GateResult<TicketDetailDto>> MyCancelAsync(Guid id, Guid user, CancellationToken ct) =>
        MyActionAsync(
            id,
            user,
            t => t.Status == TicketStatuses.Open && t.RaisedBy == user,
            "Only an open ticket you raised can be cancelled.",
            (t, name) => ChangeStatusAsync(t, TicketStatuses.Cancelled, user, name, false, "Cancelled by the resident.", ct),
            "Ticket cancelled.",
            ct
        );

    public Task<GateResult<TicketDetailDto>> MyConfirmAsync(Guid id, Guid user, CancellationToken ct) =>
        MyActionAsync(
            id,
            user,
            t => t.Status == TicketStatuses.Resolved,
            "Only a resolved ticket can be confirmed.",
            (t, name) => ChangeStatusAsync(t, TicketStatuses.Closed, user, name, false, "The resident confirmed the problem is fixed.", ct),
            "Thank you. The ticket is closed.",
            ct
        );

    public Task<GateResult<TicketDetailDto>> MyReopenAsync(Guid id, ReasonRequest r, Guid user, CancellationToken ct) =>
        MyActionAsync(
            id,
            user,
            CanReopen,
            "This ticket can no longer be reopened. Raise a new one.",
            (t, name) => ReopenAsync(t, user, name, r.Reason.Trim(), ct),
            "Ticket reopened.",
            ct
        );

    public Task<GateResult<TicketDetailDto>> MyRateAsync(Guid id, RatingRequest r, Guid user, CancellationToken ct) =>
        MyActionAsync(
            id,
            user,
            t => t.Status is TicketStatuses.Resolved or TicketStatuses.Closed && t.ResolvedAt != null,
            "You can rate a ticket once it is resolved.",
            async (t, name) =>
            {
                t.Rating = r.Rating;
                t.RatingComment = GateSupport.Clean(r.Comment);
                AddUpdate(t, UpdateKinds.Rated, user, name, false, t.RatingComment, null, r.Rating.ToString(), false);
                if (t.Status == TicketStatuses.Resolved)
                    await ChangeStatusAsync(t, TicketStatuses.Closed, user, name, false, null, ct);
                if (t.AssignedTo is { } assignee)
                    Notify(
                        t,
                        [assignee],
                        user,
                        "HELPDESK_RATED",
                        "Complaint #{{number}} rated {{rating}}/5",
                        "{{title}}",
                        Merge(await ArgsAsync(t, ct), ("rating", r.Rating.ToString()))
                    );
            },
            "Thank you for the feedback.",
            ct
        );

    private async Task<GateResult<TicketDetailDto>> MyActionAsync(
        Guid id,
        Guid user,
        Func<HelpdeskTicket, bool> allowed,
        string notAllowed,
        Func<HelpdeskTicket, string, Task> apply,
        string message,
        CancellationToken ct
    )
    {
        var ticket = await MyTicketAsync(id, user, true, ct);
        if (ticket is null)
            return GateResult<TicketDetailDto>.Fail(GateError.NotFound, NotFound);
        if (!allowed(ticket))
            return GateResult<TicketDetailDto>.Fail(GateError.Conflict, notAllowed);
        await apply(ticket, await ResidentNameAsync(user, ct));
        Touch(ticket, user);
        await SaveAsync(ct);
        return GateResult<TicketDetailDto>.Success(await DetailAsync(ticket, null, user, ct), message);
    }

    // =====================================================================================
    // Automatic closing (background)
    // =====================================================================================

    /// <summary>Closes tickets resolved more than <see cref="ReopenWindow"/> ago that nobody reopened.</summary>
    public async Task<int> AutoCloseAsync(CancellationToken ct)
    {
        var before = support.Now - ReopenWindow;
        var tickets = await db
            .HelpdeskTickets.Where(x => x.Status == TicketStatuses.Resolved && x.ResolvedAt < before && x.IsActive)
            .Take(100)
            .ToListAsync(ct);
        foreach (var t in tickets)
        {
            await ChangeStatusAsync(t, TicketStatuses.Closed, null, "Dwar", false, "Closed automatically 7 days after it was resolved.", ct);
            t.UpdatedAt = support.Now;
        }
        await db.SaveChangesAsync(ct);
        return tickets.Count;
    }

    // =====================================================================================
    // Shared
    // =====================================================================================

    private async Task<GateResult<HelpdeskTicket>> CreateAsync(
        Guid o,
        Guid c,
        Guid? unitId,
        bool commonArea,
        string category,
        string title,
        string description,
        string priority,
        IReadOnlyCollection<Guid> attachments,
        Guid user,
        string userName,
        bool byStaff,
        CancellationToken ct
    )
    {
        category = category.Trim().ToUpperInvariant();
        priority = priority.Trim().ToUpperInvariant();
        if (!TicketCategories.All.Contains(category))
            return GateResult<HelpdeskTicket>.Fail(GateError.Invalid, "Choose a valid category.");
        if (!TicketPriorities.All.Contains(priority))
            return GateResult<HelpdeskTicket>.Fail(GateError.Invalid, "Choose a valid priority.");
        var now = support.Now;
        var ticket = new HelpdeskTicket
        {
            OrganizationId = o,
            CommunityId = c,
            Number = (await db.HelpdeskTickets.Where(x => x.CommunityId == c).MaxAsync(x => (int?)x.Number, ct) ?? 0) + 1,
            UnitId = unitId,
            IsCommonArea = commonArea || unitId is null,
            Category = category,
            Title = title.Trim(),
            Description = description.Trim(),
            Priority = priority,
            RaisedBy = user,
            RaisedByName = userName,
            DueAt = now + TicketPriorities.Target(priority),
            LastActivityAt = now,
            CreatedAt = now,
            CreatedBy = user,
        };
        if (await AttachAsync(attachments, user, ticket.Id, ct) is { } attachError)
            return GateResult<HelpdeskTicket>.Fail(GateError.Invalid, attachError);
        db.HelpdeskTickets.Add(ticket);
        AddUpdate(ticket, UpdateKinds.Created, user, userName, byStaff, null, null, TicketStatuses.Open, false);
        var args = await ArgsAsync(ticket, ct);
        // Managers hear about every new ticket (except their own).
        Notify(
            ticket,
            await external.CommunityMembersAsync(c, PermissionCodes.HelpdeskManage, ct) ?? [],
            user,
            "HELPDESK_NEW",
            "New complaint #{{number}}",
            "{{flat}}: {{title}}",
            args
        );
        support.Audit(o, c, unitId, user, "helpdesk.ticket_raised", new { ticket.Number, ticket.Category, ticket.Priority });
        await SaveAsync(ct);
        return GateResult<HelpdeskTicket>.Success(ticket, $"Ticket #{ticket.Number} raised.");
    }

    private async Task ChangeStatusAsync(HelpdeskTicket t, string next, Guid? actor, string actorName, bool byStaff, string? note, CancellationToken ct)
    {
        var now = support.Now;
        var from = t.Status;
        if (from == TicketStatuses.Resolved && next is TicketStatuses.InProgress or TicketStatuses.Open)
        {
            await ReopenAsync(t, actor, actorName, note ?? "Reopened by staff.", ct, byStaff);
            return;
        }
        t.Status = next;
        if (next == TicketStatuses.Resolved)
        {
            t.ResolvedAt = now;
            t.ClosedAt = null;
        }
        if (next is TicketStatuses.Closed or TicketStatuses.Cancelled)
            t.ClosedAt = now;
        AddUpdate(t, UpdateKinds.Status, actor, actorName, byStaff, note, from, next, false);
        var args = await ArgsAsync(t, ct);
        if (byStaff)
        {
            if (next == TicketStatuses.Resolved)
            {
                Notify(
                    t,
                    await ResidentRecipientsAsync(t, ct),
                    actor,
                    "HELPDESK_RESOLVED",
                    "Complaint #{{number}} resolved",
                    "Please confirm the fix, or reopen it within 7 days if the problem is still there: {{title}}",
                    args
                );
                await EmailResolvedAsync(t, ct);
            }
            else
                Notify(
                    t,
                    await ResidentRecipientsAsync(t, ct),
                    actor,
                    "HELPDESK_STATUS",
                    "Complaint #{{number}}: {{status}}",
                    "{{title}}",
                    Merge(args, ("status", StatusLabel(next)))
                );
        }
        else if (actor is null)
            Notify(t, await ResidentRecipientsAsync(t, ct), null, "HELPDESK_CLOSED", "Complaint #{{number}} closed", "{{title}}", args);
        else if (next == TicketStatuses.Cancelled)
            Notify(t, await StaffRecipientsAsync(t, ct), actor, "HELPDESK_STATUS", "Complaint #{{number}}: {{status}}", "{{title}}", Merge(args, ("status", StatusLabel(next))));
    }

    private async Task ReopenAsync(HelpdeskTicket t, Guid? actor, string actorName, string reason, CancellationToken ct, bool byStaff = false)
    {
        var now = support.Now;
        var from = t.Status;
        t.Status = t.AssignedTo is null ? TicketStatuses.Open : TicketStatuses.InProgress;
        t.ResolvedAt = null;
        t.ClosedAt = null;
        t.Rating = null;
        t.RatingComment = null;
        t.ReopenCount++;
        t.DueAt = now + TicketPriorities.Target(t.Priority);
        AddUpdate(t, UpdateKinds.Status, actor, actorName, byStaff, reason, from, t.Status, false);
        if (!byStaff)
            Notify(t, await StaffRecipientsAsync(t, ct), actor, "HELPDESK_REOPENED", "Complaint #{{number}} reopened", "{{title}}", await ArgsAsync(t, ct));
    }

    /// <summary>A resolved (or since closed) ticket can be reopened for <see cref="ReopenWindow"/> after it was resolved.</summary>
    private bool CanReopen(HelpdeskTicket t) =>
        t.ResolvedAt is { } resolved
        && t.Status is TicketStatuses.Resolved or TicketStatuses.Closed
        && support.Now - resolved <= ReopenWindow;

    /// <summary>Statuses the staff member may move the ticket to now.</summary>
    private static string[] NextStatuses(HelpdeskTicket t, Staff staff)
    {
        if (!staff.Works(t))
            return [];
        if (TicketStatuses.Active.Contains(t.Status))
        {
            string[] work = [TicketStatuses.InProgress, TicketStatuses.OnHold, TicketStatuses.Resolved];
            return (staff.Manage ? work.Append(TicketStatuses.Cancelled) : work).Where(x => x != t.Status).ToArray();
        }
        if (t.Status == TicketStatuses.Resolved)
            return staff.Manage ? [TicketStatuses.InProgress, TicketStatuses.Closed] : [TicketStatuses.InProgress];
        return [];
    }

    private static string StatusLabel(string status) =>
        status switch
        {
            TicketStatuses.InProgress => "In progress",
            TicketStatuses.OnHold => "On hold",
            TicketStatuses.Resolved => "Resolved",
            TicketStatuses.Closed => "Closed",
            TicketStatuses.Cancelled => "Cancelled",
            _ => "Open",
        };

    private IQueryable<HelpdeskTicket> VisibleTo(Staff staff, IQueryable<HelpdeskTicket> q) =>
        staff.SeesAll ? q : q.Where(x => x.AssignedTo == staff.User);

    private async Task<(Staff? Staff, HelpdeskTicket? Ticket, GateResult<TicketDetailDto>? Error)> StaffTicketAsync(
        Guid id,
        Guid o,
        Guid c,
        Guid user,
        CancellationToken ct,
        bool track = false
    )
    {
        var staff = await StaffAsync(o, c, user, ct);
        if (staff is null)
            return (null, null, GateResult<TicketDetailDto>.Fail(GateError.NotFound, NoAccess));
        var q = track ? db.HelpdeskTickets : db.HelpdeskTickets.AsNoTracking();
        var ticket = await q.SingleOrDefaultAsync(x => x.Id == id && x.OrganizationId == o && x.CommunityId == c && x.IsActive, ct);
        return ticket is null || !staff.CanSee(ticket)
            ? (staff, null, GateResult<TicketDetailDto>.Fail(GateError.NotFound, NotFound))
            : (staff, ticket, null);
    }

    private async Task<HelpdeskTicket?> MyTicketAsync(Guid id, Guid user, bool track, CancellationToken ct)
    {
        var q = track ? db.HelpdeskTickets : db.HelpdeskTickets.AsNoTracking();
        var ticket = await q.SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
        if (ticket is null)
            return null;
        if (ticket.RaisedBy == user)
            return ticket;
        var units = (await support.MyUnitsAsync(user, ct)).Select(x => x.UnitId);
        return ticket.UnitId is { } unit && units.Contains(unit) ? ticket : null;
    }

    private HelpdeskUpdate AddUpdate(
        HelpdeskTicket t,
        string kind,
        Guid? author,
        string authorName,
        bool byStaff,
        string? body,
        string? from,
        string? to,
        bool internalNote
    )
    {
        var update = new HelpdeskUpdate
        {
            TicketId = t.Id,
            Kind = kind,
            AuthorUserId = author,
            AuthorName = authorName,
            ByStaff = byStaff,
            Body = body,
            FromValue = from?.Length > 50 ? from[..50] : from,
            ToValue = to?.Length > 50 ? to[..50] : to,
            IsInternal = internalNote,
            CreatedAt = support.Now,
            CreatedBy = author,
        };
        db.HelpdeskUpdates.Add(update);
        return update;
    }

    private void Touch(HelpdeskTicket t, Guid user)
    {
        t.LastActivityAt = support.Now;
        t.UpdatedAt = support.Now;
        t.UpdatedBy = user;
        t.Version = Guid.NewGuid();
    }

    private async Task<string?> AttachAsync(IReadOnlyCollection<Guid> fileIds, Guid user, Guid owner, CancellationToken ct)
    {
        if (fileIds.Count > MaxAttachments)
            return $"Attach at most {MaxAttachments} files.";
        foreach (var fileId in fileIds.Distinct())
            if (await support.Files.AttachAsync(fileId, FilePurposes.HelpdeskAttachment, user, owner, ct) is null)
                return "An attachment was not found. Upload it again.";
        return null;
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InvalidOperationException("The ticket was changed by someone else. Reload and try again.");
        }
    }

    // ---------- people ----------

    private async Task<Guid[]> ResidentRecipientsAsync(HelpdeskTicket t, CancellationToken ct)
    {
        var users = new HashSet<Guid>();
        if (t.UnitId is { } unit)
            users.UnionWith(await support.UnitResidentUserIdsAsync(unit, ct));
        if (await db.Residents.AnyAsync(x => x.UserId == t.RaisedBy && x.IsActive, ct))
            users.Add(t.RaisedBy);
        return users.ToArray();
    }

    /// <summary>The assignee, or the community's managers while nobody is assigned.</summary>
    private async Task<Guid[]> StaffRecipientsAsync(HelpdeskTicket t, CancellationToken ct) =>
        t.AssignedTo is { } assignee ? [assignee] : await external.CommunityMembersAsync(t.CommunityId, PermissionCodes.HelpdeskManage, ct) ?? [];

    private async Task<string> ResidentNameAsync(Guid user, CancellationToken ct) =>
        await db.Residents.Where(x => x.UserId == user && x.IsActive).Select(x => x.FirstName + " " + x.LastName).FirstOrDefaultAsync(ct)
        ?? "Resident";

    private async Task<string> StaffNameAsync(Guid user, CancellationToken ct) =>
        (await external.UserEmailsAsync([user], ct) ?? []).GetValueOrDefault(user) ?? "Staff";

    // ---------- notifications ----------

    private async Task<Dictionary<string, string>> ArgsAsync(HelpdeskTicket t, CancellationToken ct) =>
        new()
        {
            ["number"] = t.Number.ToString(),
            ["title"] = t.Title,
            ["flat"] = t.UnitId is { } u && !t.IsCommonArea ? (await support.UnitLabelsAsync([u], ct)).GetValueOrDefault(u, "?") : "Common area",
        };

    private static Dictionary<string, string> Merge(Dictionary<string, string> args, params (string Key, string Value)[] more)
    {
        foreach (var (k, v) in more)
            args[k] = v;
        return args;
    }

    private void Notify(
        HelpdeskTicket t,
        IEnumerable<Guid> recipients,
        Guid? actor,
        string eventCode,
        string titleKey,
        string messageKey,
        IReadOnlyDictionary<string, string> args
    )
    {
        foreach (var user in recipients.Distinct().Where(x => x != actor))
            db.InternalNotifications.Add(
                Notifications.Services.Notifications.Build(
                    t.OrganizationId,
                    t.CommunityId,
                    user,
                    eventCode,
                    titleKey,
                    messageKey,
                    args,
                    "HelpdeskTicket",
                    t.Id,
                    actor
                )
            );
    }

    /// <summary>Emails the resident who raised the ticket that it is resolved, in their app language.</summary>
    private async Task EmailResolvedAsync(HelpdeskTicket t, CancellationToken ct)
    {
        if (emailOptions is null || texts is null)
            return;
        var resident = await db.Residents.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == t.RaisedBy && x.IsActive && x.Email != null, ct);
        if (resident is null)
            return;
        var language = await db
            .DeviceTokens.Where(x => x.UserId == t.RaisedBy && x.IsActive)
            .OrderByDescending(x => x.LastSeenAt)
            .Select(x => x.Language)
            .FirstOrDefaultAsync(ct);
        var args = await ArgsAsync(t, ct);
        args["name"] = resident.FirstName;
        string T(string key) => texts.Render(key, args, NotificationTexts.NormalizeLanguage(language));
        var title = T("Complaint #{{number}} resolved");
        db.EmailMessages.Add(
            EmailComposer.Compose(
                resident.Email!,
                $"{resident.FirstName} {resident.LastName}",
                "helpdesk.resolved",
                $"Dwar · {title}",
                title,
                [
                    T("Hello {{name}},"),
                    T("Your complaint \"{{title}}\" ({{flat}}) was marked as resolved."),
                    T("Please confirm the fix, or reopen it within 7 days if the problem is still there: {{title}}"),
                ],
                T("Open Dwar"),
                emailOptions.AppUrl,
                T("You received this email because you raised a complaint on Dwar.")
            )
        );
    }

    // ---------- mapping ----------

    private async Task<List<TicketDto>> MapAsync(IReadOnlyCollection<HelpdeskTicket> rows, CancellationToken ct)
    {
        var labels = await support.UnitLabelsAsync(rows.Where(x => x.UnitId != null).Select(x => x.UnitId!.Value), ct);
        var now = support.Now;
        return rows.Select(x => Map(x, labels, now)).ToList();
    }

    private static TicketDto Map(HelpdeskTicket x, IReadOnlyDictionary<Guid, string> labels, DateTimeOffset now)
    {
        var flat = x.UnitId is { } u ? labels.GetValueOrDefault(u, "?") : null;
        return new(
            x.Id,
            x.Number,
            x.OrganizationId,
            x.CommunityId,
            x.UnitId,
            x.IsCommonArea ? (flat is null ? "Common area" : $"Common area · {flat}") : flat ?? "?",
            x.IsCommonArea,
            x.Category,
            x.Title,
            x.Priority,
            x.Status,
            x.RaisedByName,
            x.AssignedTo,
            x.AssignedToName,
            x.CreatedAt,
            x.DueAt,
            TicketStatuses.Active.Contains(x.Status) && now > x.DueAt,
            x.ResolvedAt,
            x.ClosedAt,
            x.ReopenCount,
            x.Rating,
            x.RatingComment,
            x.LastActivityAt
        );
    }

    /// <summary>The ticket with its timeline. Residents (<paramref name="resident"/>) never see internal notes or staff emails.</summary>
    private async Task<TicketDetailDto> DetailAsync(HelpdeskTicket t, Staff? staff, Guid? resident, CancellationToken ct)
    {
        var updates = await db
            .HelpdeskUpdates.AsNoTracking()
            .Where(x => x.TicketId == t.Id && x.IsActive && (staff != null || !x.IsInternal))
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);
        var owners = updates.Select(x => x.Id).Append(t.Id).ToArray();
        var files = await db
            .StoredFiles.AsNoTracking()
            .Where(x => x.Purpose == FilePurposes.HelpdeskAttachment && x.IsActive && x.OwnerId != null && owners.Contains(x.OwnerId.Value))
            .OrderBy(x => x.AttachedAt)
            .ToListAsync(ct);
        AttachmentDto[] FilesOf(Guid owner) =>
            files.Where(x => x.OwnerId == owner).Select(x => new AttachmentDto(x.Id, x.FileName, x.ContentType, x.SizeBytes, support.Links.Url(x.Id)!)).ToArray();

        var ticket = (await MapAsync([t], ct))[0];
        if (staff is null)
            ticket = ticket with { AssignedToName = null };
        var actions = staff is not null
            ? new TicketActionsDto(
                staff.Works(t) && t.Status != TicketStatuses.Cancelled,
                staff.Works(t),
                staff.Manage && TicketStatuses.Active.Contains(t.Status),
                staff.Manage && TicketStatuses.Active.Contains(t.Status),
                NextStatuses(t, staff),
                false,
                false,
                false,
                false
            )
            : new TicketActionsDto(
                t.Status is not (TicketStatuses.Cancelled or TicketStatuses.Closed),
                false,
                false,
                false,
                [],
                t.Status == TicketStatuses.Open && t.RaisedBy == resident,
                t.Status == TicketStatuses.Resolved,
                CanReopen(t),
                t.Status is TicketStatuses.Resolved or TicketStatuses.Closed && t.ResolvedAt != null && t.Rating == null
            );
        return new(
            ticket,
            t.Description,
            FilesOf(t.Id),
            updates
                .Select(x => new TicketUpdateDto(
                    x.Id,
                    x.Kind,
                    // Residents see "Society staff", not the staff member's email address.
                    staff is null && x.ByStaff ? "Society staff" : x.AuthorName,
                    x.ByStaff,
                    x.Body,
                    staff is null && x.Kind == UpdateKinds.Assigned ? null : x.FromValue,
                    staff is null && x.Kind == UpdateKinds.Assigned ? null : x.ToValue,
                    x.IsInternal,
                    x.CreatedAt,
                    FilesOf(x.Id)
                ))
                .ToArray(),
            actions
        );
    }

    private static GateResult<TicketDetailDto> Fail<T>(GateResult<T> r) => GateResult<TicketDetailDto>.Fail(r.Error, r.Message!);
}
