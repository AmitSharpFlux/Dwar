using Dwar.Resident.Api.Common.Authorization;
using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Email;
using Dwar.Resident.Api.Modules.Gate.Services;
using Dwar.Resident.Api.Modules.Helpdesk.Dtos;
using Dwar.Resident.Api.Modules.Helpdesk.Entities;
using Dwar.Resident.Api.Modules.Helpdesk.Services;
using Dwar.Resident.Api.Modules.Notifications.Services;
using Dwar.Resident.Api.Modules.Residents.Entities;
using Dwar.Resident.Api.Modules.Units.Entities;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests.Resident;

/// <summary>Helpdesk end to end on the service layer: residents, the manager and an assigned technician.</summary>
public sealed class HelpdeskTests : IDisposable
{
    private readonly ResidentDbContext db = new(
        new DbContextOptionsBuilder<ResidentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
    );
    private readonly IExternalDirectory external = Substitute.For<IExternalDirectory>();
    private readonly ManualClock clock = new(new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero));
    private readonly HelpdeskService helpdesk;
    private readonly CancellationToken ct = CancellationToken.None;

    private readonly Guid org = Guid.NewGuid();
    private readonly Guid community = Guid.NewGuid();
    private readonly Guid manager = Guid.NewGuid();
    private readonly Guid technician = Guid.NewGuid();
    private readonly Guid priya = Guid.NewGuid();
    private readonly Guid neha = Guid.NewGuid();
    private readonly Guid arjun = Guid.NewGuid();
    private readonly Guid flatA101;
    private readonly Guid flatB202;

    /// <summary>Whose permissions the directory answers with (the "signed-in" staff member).</summary>
    private Guid signedIn;

    public HelpdeskTests()
    {
        external
            .CommunityPermissionAsync(community, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(c =>
            {
                var permission = c.ArgAt<string>(1);
                return signedIn == manager ? permission != PermissionCodes.HelpdeskWork || true
                    : signedIn == technician ? permission == PermissionCodes.HelpdeskWork
                    : false;
            });
        external.CommunityMembersAsync(community, PermissionCodes.HelpdeskManage, Arg.Any<CancellationToken>()).Returns([manager]);
        external.CommunityMembersAsync(community, PermissionCodes.HelpdeskWork, Arg.Any<CancellationToken>()).Returns([technician, manager]);
        external
            .UserEmailsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<Guid, string> { [manager] = "manager@demo.local", [technician] = "tech@demo.local" });
        helpdesk = new HelpdeskService(
            db,
            external,
            new GateSupport(db, clock),
            NotificationTexts.Shared,
            new EmailOptions { AppUrl = "https://app.example.com" }
        );

        flatA101 = AddUnit("A-101");
        flatB202 = AddUnit("B-202");
        AddResident(priya, flatA101, "Priya", "priya@example.com");
        AddResident(neha, flatA101, "Neha", null);
        AddResident(arjun, flatB202, "Arjun", null);
        db.SaveChanges();
    }

    public void Dispose() => db.Dispose();

    private Guid AddUnit(string number)
    {
        var unit = new ResidentialUnit
        {
            OrganizationId = org,
            CommunityId = community,
            UnitNumber = number,
            UnitTypeId = Guid.NewGuid(),
            OccupancyStatusId = Guid.NewGuid(),
        };
        db.Units.Add(unit);
        return unit.Id;
    }

    private void AddResident(Guid userId, Guid unitId, string name, string? email)
    {
        var resident = new ResidentProfile
        {
            UserId = userId,
            FirstName = name,
            LastName = "Test",
            Email = email,
            ResidentTypeId = Guid.NewGuid(),
        };
        var scope = new ResidentCommunityScope
        {
            Resident = resident,
            OrganizationId = org,
            CommunityId = community,
            ApprovalStatusId = Guid.NewGuid(),
            ApprovalStatusCode = "APPROVED",
        };
        db.Residents.Add(resident);
        db.ResidentCommunityScopes.Add(scope);
        db.ResidentUnitAssignments.Add(
            new ResidentUnitAssignment
            {
                ResidentScope = scope,
                ResidentId = resident.Id,
                UnitId = unitId,
                RelationshipTypeId = Guid.NewGuid(),
                StartDate = new DateOnly(2026, 1, 1),
            }
        );
    }

    private async Task<TicketDetailDto> Raise(Guid user = default, Guid? unit = null, bool urgent = false)
    {
        var result = await helpdesk.MyCreateAsync(
            new MyTicketRequest
            {
                UnitId = unit ?? flatA101,
                Category = "plumbing",
                Title = "Kitchen tap leaking",
                Description = "Water drips all night.",
                Urgent = urgent,
            },
            user == default ? priya : user,
            ct
        );
        Assert.True(result.Ok, result.Message);
        return result.Value!;
    }

    private Task<int> NotificationsFor(Guid user, string code) =>
        db.InternalNotifications.CountAsync(x => x.RecipientUserId == user && x.EventCode == code);

    private async Task Assign(Guid ticket, Guid? to)
    {
        signedIn = manager;
        var r = await helpdesk.AssignAsync(ticket, new AssignRequest { OrganizationId = org, CommunityId = community, AssigneeUserId = to }, manager, ct);
        Assert.True(r.Ok, r.Message);
    }

    private async Task<GateResult<TicketDetailDto>> Status(Guid ticket, Guid user, string status, string? note = null)
    {
        signedIn = user;
        return await helpdesk.StaffStatusAsync(
            ticket,
            new StatusRequest
            {
                OrganizationId = org,
                CommunityId = community,
                Status = status,
                Note = note,
            },
            user,
            ct
        );
    }

    [Fact]
    public async Task Resident_RaisesATicketForTheirFlat_AndTheManagerIsTold()
    {
        var first = await Raise(urgent: true);
        var second = await Raise(neha);
        Assert.Equal(1, first.Ticket.Number);
        Assert.Equal(2, second.Ticket.Number);
        Assert.Equal("PLUMBING", first.Ticket.Category);
        Assert.Equal(TicketPriorities.Urgent, first.Ticket.Priority);
        Assert.Equal(clock.Now.AddHours(4), first.Ticket.DueAt);
        Assert.Equal("A-101", first.Ticket.UnitLabel);
        Assert.Equal("Priya Test", first.Ticket.RaisedByName);
        Assert.Equal(2, await NotificationsFor(manager, "HELPDESK_NEW"));
        Assert.True(first.Actions.CanCancel);

        // Not for someone else's flat.
        var refused = await helpdesk.MyCreateAsync(
            new MyTicketRequest
            {
                UnitId = flatB202,
                Category = "PLUMBING",
                Title = "Not mine",
                Description = "Not mine",
            },
            priya,
            ct
        );
        Assert.Equal(GateError.NotFound, refused.Error);

        // Everyone in A-101 sees the flat's tickets; B-202 does not.
        Assert.Equal(2, (await helpdesk.MyTicketsAsync(neha, false, 1, 20, ct)).TotalCount);
        Assert.Equal(0, (await helpdesk.MyTicketsAsync(arjun, false, 1, 20, ct)).TotalCount);
        Assert.Equal(GateError.NotFound, (await helpdesk.MyDetailAsync(first.Ticket.Id, arjun, ct)).Error);
    }

    [Fact]
    public async Task Manager_AssignsStaff_AndOnlyHelpdeskStaffCanBeAssigned()
    {
        var t = await Raise();
        signedIn = manager;
        var notStaff = await helpdesk.AssignAsync(
            t.Ticket.Id,
            new AssignRequest
            {
                OrganizationId = org,
                CommunityId = community,
                AssigneeUserId = priya,
            },
            manager,
            ct
        );
        Assert.Equal(GateError.Invalid, notStaff.Error);

        await Assign(t.Ticket.Id, technician);
        Assert.Equal(1, await NotificationsFor(technician, "HELPDESK_ASSIGNED"));
        Assert.Equal(1, await NotificationsFor(priya, "HELPDESK_ASSIGNED_RESIDENT"));
        Assert.Equal(1, await NotificationsFor(neha, "HELPDESK_ASSIGNED_RESIDENT"));

        // Residents don't see who (staff email addresses stay private).
        var mine = (await helpdesk.MyDetailAsync(t.Ticket.Id, priya, ct)).Value!;
        Assert.Null(mine.Ticket.AssignedToName);
        Assert.All(mine.Updates.Where(u => u.ByStaff), u => Assert.Equal("Society staff", u.AuthorName));
        Assert.DoesNotContain(mine.Updates, u => u.ToValue == "tech@demo.local");
    }

    [Fact]
    public async Task Technician_SeesOnlyAssignedTickets_AndWorksThem()
    {
        var mineTicket = await Raise();
        await Raise(arjun, flatB202);
        await Assign(mineTicket.Ticket.Id, technician);

        signedIn = technician;
        var list = await helpdesk.ListAsync(org, community, new TicketFilter(), technician, ct);
        Assert.Equal(mineTicket.Ticket.Id, Assert.Single(list.Value!.Items).Id);

        Assert.Equal(GateError.Invalid, (await Status(mineTicket.Ticket.Id, technician, TicketStatuses.Cancelled, "no")).Error);
        Assert.Equal(GateError.Invalid, (await Status(mineTicket.Ticket.Id, technician, TicketStatuses.OnHold)).Error); // needs a note
        Assert.True((await Status(mineTicket.Ticket.Id, technician, TicketStatuses.InProgress)).Ok);
        var resolved = await Status(mineTicket.Ticket.Id, technician, TicketStatuses.Resolved, "Washer replaced.");
        Assert.True(resolved.Ok, resolved.Message);
        Assert.Equal(1, await NotificationsFor(priya, "HELPDESK_RESOLVED"));

        // The resident who raised it gets an email in their app language (English here).
        var email = await db.EmailMessages.SingleAsync();
        Assert.Equal("priya@example.com", email.ToAddress);
        Assert.Equal("Dwar · Complaint #1 resolved", email.Subject);
    }

    [Fact]
    public async Task InternalNotes_AreHiddenFromResidents()
    {
        var t = await Raise();
        signedIn = manager;
        var note = await helpdesk.StaffCommentAsync(
            t.Ticket.Id,
            new StaffCommentRequest
            {
                OrganizationId = org,
                CommunityId = community,
                Body = "Plumber charges extra on Sunday.",
                Internal = true,
            },
            manager,
            ct
        );
        Assert.True(note.Ok);
        await helpdesk.StaffCommentAsync(
            t.Ticket.Id,
            new StaffCommentRequest
            {
                OrganizationId = org,
                CommunityId = community,
                Body = "Plumber visits tomorrow 10am.",
            },
            manager,
            ct
        );
        Assert.Equal(1, await NotificationsFor(priya, "HELPDESK_REPLY"));

        var resident = (await helpdesk.MyDetailAsync(t.Ticket.Id, priya, ct)).Value!;
        Assert.DoesNotContain(resident.Updates, u => u.IsInternal);
        Assert.Contains(resident.Updates, u => u.Body == "Plumber visits tomorrow 10am.");
        signedIn = manager;
        var staffView = (await helpdesk.StaffDetailAsync(t.Ticket.Id, org, community, manager, ct)).Value!;
        Assert.Contains(staffView.Updates, u => u.IsInternal);

        // A resident reply goes to the managers while nobody is assigned.
        await helpdesk.MyCommentAsync(t.Ticket.Id, new CommentRequest { Body = "10am is fine." }, priya, ct);
        Assert.Equal(1, await NotificationsFor(manager, "HELPDESK_RESIDENT_REPLY"));
    }

    [Fact]
    public async Task Resident_CanReopenWithinSevenDays_ThenConfirmAndRate()
    {
        var t = await Raise();
        await Assign(t.Ticket.Id, technician);
        await Status(t.Ticket.Id, technician, TicketStatuses.Resolved, "Fixed.");

        var reopened = await helpdesk.MyReopenAsync(t.Ticket.Id, new ReasonRequest { Reason = "Still leaking." }, priya, ct);
        Assert.True(reopened.Ok, reopened.Message);
        Assert.Equal(TicketStatuses.InProgress, reopened.Value!.Ticket.Status);
        Assert.Equal(1, reopened.Value.Ticket.ReopenCount);
        Assert.Equal(1, await NotificationsFor(technician, "HELPDESK_REOPENED"));

        await Status(t.Ticket.Id, technician, TicketStatuses.Resolved, "New tap fitted.");
        var confirmed = await helpdesk.MyConfirmAsync(t.Ticket.Id, neha, ct);
        Assert.Equal(TicketStatuses.Closed, confirmed.Value!.Ticket.Status);
        Assert.True(confirmed.Value.Actions.CanRate);

        var rated = await helpdesk.MyRateAsync(t.Ticket.Id, new RatingRequest { Rating = 4, Comment = "Quick" }, priya, ct);
        Assert.Equal(4, rated.Value!.Ticket.Rating);
        Assert.False(rated.Value.Actions.CanRate);
        Assert.Equal(1, await NotificationsFor(technician, "HELPDESK_RATED"));

        // Long after it was resolved, it can no longer be reopened.
        clock.Now = clock.Now.AddDays(8);
        Assert.Equal(GateError.Conflict, (await helpdesk.MyReopenAsync(t.Ticket.Id, new ReasonRequest { Reason = "Again!" }, priya, ct)).Error);
    }

    [Fact]
    public async Task OnlyTheRaiser_CanCancelAnOpenTicket()
    {
        var t = await Raise();
        Assert.Equal(GateError.Conflict, (await helpdesk.MyCancelAsync(t.Ticket.Id, neha, ct)).Error);
        var cancelled = await helpdesk.MyCancelAsync(t.Ticket.Id, priya, ct);
        Assert.Equal(TicketStatuses.Cancelled, cancelled.Value!.Ticket.Status);
        Assert.False(cancelled.Value.Actions.CanComment);
    }

    [Fact]
    public async Task ResolvedTickets_CloseAutomaticallyAfterSevenDays()
    {
        var t = await Raise();
        await Status(t.Ticket.Id, manager, TicketStatuses.Resolved, "Done.");
        clock.Now = clock.Now.AddDays(6);
        Assert.Equal(0, await helpdesk.AutoCloseAsync(ct));
        clock.Now = clock.Now.AddDays(2);
        Assert.Equal(1, await helpdesk.AutoCloseAsync(ct));
        Assert.Equal(TicketStatuses.Closed, (await db.HelpdeskTickets.SingleAsync()).Status);
        Assert.Equal(1, await NotificationsFor(priya, "HELPDESK_CLOSED"));
    }

    [Fact]
    public async Task Summary_CountsOverdueAndUnassigned_AndStrangersSeeNothing()
    {
        var urgent = await Raise(urgent: true);
        await Raise(arjun, flatB202);
        await Status(urgent.Ticket.Id, manager, TicketStatuses.InProgress);
        clock.Now = clock.Now.AddHours(5);

        signedIn = manager;
        var summary = (await helpdesk.SummaryAsync(org, community, manager, ct)).Value!;
        Assert.Equal(1, summary.Open);
        Assert.Equal(1, summary.InProgress);
        Assert.Equal(1, summary.Overdue);
        Assert.Equal(2, summary.Unassigned);
        var overdue = await helpdesk.ListAsync(org, community, new TicketFilter { OverdueOnly = true }, manager, ct);
        Assert.True(Assert.Single(overdue.Value!.Items).Overdue);
        var search = await helpdesk.ListAsync(org, community, new TicketFilter { Search = "B-202" }, manager, ct);
        Assert.Single(search.Value!.Items);

        signedIn = priya;
        Assert.Equal(GateError.NotFound, (await helpdesk.SummaryAsync(org, community, priya, ct)).Error);
    }
}
