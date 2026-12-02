using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Buildings.Entities;
using Dwar.Resident.Api.Modules.Gate.Dtos;
using Dwar.Resident.Api.Modules.Gate.Entities;
using Dwar.Resident.Api.Modules.Gate.Services;
using Dwar.Resident.Api.Modules.Residents.Entities;
using Dwar.Resident.Api.Modules.Units.Entities;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Dwar.MasterData.Api.Tests.Resident;

/// <summary>A clock the tests move by hand.</summary>
internal sealed class ManualClock(DateTimeOffset start) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = start;

    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>
/// Gate & visitor workflows end to end on the service layer: guard desk, resident decisions, passes, parcels,
/// daily help, vehicles and emergency alerts. Organization/community access is substituted.
/// </summary>
public sealed class GateWorkflowTests : IDisposable
{
    private readonly ResidentDbContext db = new(
        new DbContextOptionsBuilder<ResidentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options
    );
    private readonly IExternalDirectory external = Substitute.For<IExternalDirectory>();
    private readonly ManualClock clock = new(new DateTimeOffset(2026, 11, 27, 9, 0, 0, TimeSpan.Zero));
    private readonly GateDeskService desk;
    private readonly ResidentGateService residents;
    private readonly CancellationToken ct = CancellationToken.None;

    private readonly Guid org = Guid.NewGuid();
    private readonly Guid community = Guid.NewGuid();
    private readonly Guid guard = Guid.NewGuid();
    private readonly Guid priya = Guid.NewGuid();
    private readonly Guid neha = Guid.NewGuid();
    private readonly Guid arjun = Guid.NewGuid();
    private readonly Guid pendingResident = Guid.NewGuid();
    private readonly Guid flatA101;
    private readonly Guid flatB202;

    public GateWorkflowTests()
    {
        external.OrganizationAccessibleAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        external.CommunityAccessibleAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        var support = new GateSupport(db, clock);
        desk = new GateDeskService(db, external, support);
        residents = new ResidentGateService(db, support, desk);

        var tower = new Building
        {
            OrganizationId = org,
            CommunityId = community,
            Code = "A",
            Name = "Tower A",
        };
        db.Buildings.Add(tower);
        flatA101 = AddUnit(tower.Id, "A-101");
        flatB202 = AddUnit(null, "B-202");
        // Priya and Neha live in A-101, Arjun in B-202; one user's registration is still pending.
        AddResident(priya, flatA101, "APPROVED");
        AddResident(neha, flatA101, "APPROVED");
        AddResident(arjun, flatB202, "APPROVED");
        AddResident(pendingResident, flatA101, "PENDING");
        db.SaveChanges();
    }

    public void Dispose() => db.Dispose();

    private Guid AddUnit(Guid? buildingId, string number)
    {
        var unit = new ResidentialUnit
        {
            OrganizationId = org,
            CommunityId = community,
            BuildingId = buildingId,
            UnitNumber = number,
            UnitTypeId = Guid.NewGuid(),
            OccupancyStatusId = Guid.NewGuid(),
        };
        db.Units.Add(unit);
        return unit.Id;
    }

    private void AddResident(Guid userId, Guid unitId, string status)
    {
        var resident = new ResidentProfile
        {
            UserId = userId,
            FirstName = "R",
            LastName = userId.ToString()[..4],
            ResidentTypeId = Guid.NewGuid(),
        };
        var scope = new ResidentCommunityScope
        {
            Resident = resident,
            OrganizationId = org,
            CommunityId = community,
            ApprovalStatusId = Guid.NewGuid(),
            ApprovalStatusCode = status,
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

    private WalkInRequest WalkIn(Guid unit, string type = VisitorTypes.Guest, bool leaveAtGate = false) =>
        new()
        {
            OrganizationId = org,
            CommunityId = community,
            UnitId = unit,
            VisitorType = type,
            VisitorName = "Rahul",
            Company = type == VisitorTypes.Delivery ? "Swift Parcels" : null,
            VehicleNumber = "mh 12 ab 1234",
            LeaveAtGate = leaveAtGate,
        };

    private CheckInRequest In(bool byPhone = false) =>
        new()
        {
            OrganizationId = org,
            CommunityId = community,
            ConfirmedByPhone = byPhone,
        };

    private CommunityOnlyRequest Scope() => new() { OrganizationId = org, CommunityId = community };

    private CodeRequest Code(string code) =>
        new()
        {
            OrganizationId = org,
            CommunityId = community,
            Code = code,
        };

    private List<string> NotificationsFor(Guid user) =>
        db.InternalNotifications.Where(x => x.RecipientUserId == user).OrderBy(x => x.CreatedAt).Select(x => x.EventCode).ToList();

    [Fact]
    public async Task WalkIn_NotifiesOnlyApprovedResidentsOfTheFlat_ThenApproveCheckInCheckOut()
    {
        var created = await desk.WalkInAsync(WalkIn(flatA101), guard, ct);
        Assert.True(created.Ok);
        Assert.Equal(VisitStatuses.PendingApproval, created.Value!.Status);
        Assert.Equal(2, created.Value.ResidentsNotified);
        Assert.Equal("Tower A · A-101", created.Value.UnitLabel);
        Assert.Equal("MH12AB1234", created.Value.VehicleNumber);
        Assert.Equal(["GATE_APPROVAL_REQUEST"], NotificationsFor(priya));
        Assert.Equal(["GATE_APPROVAL_REQUEST"], NotificationsFor(neha));
        Assert.Empty(NotificationsFor(arjun));
        Assert.Empty(NotificationsFor(pendingResident));

        // Guard cannot let them in before a decision.
        Assert.Equal(GateError.Conflict, (await desk.CheckInAsync(created.Value.Id, In(), guard, ct)).Error);

        var approved = await residents.DecideAsync(priya, created.Value.Id, approve: true, null, ct);
        Assert.True(approved.Ok);
        Assert.Contains("GATE_VISITOR_APPROVED", NotificationsFor(neha));

        var inside = await desk.CheckInAsync(created.Value.Id, In(), guard, ct);
        Assert.Equal(VisitStatuses.CheckedIn, inside.Value!.Status);
        clock.Now = clock.Now.AddMinutes(45);
        var left = await desk.CheckOutAsync(created.Value.Id, Scope(), guard, ct);
        Assert.Equal(VisitStatuses.CheckedOut, left.Value!.Status);
        Assert.Contains("GATE_VISITOR_LEFT", NotificationsFor(priya));
        Assert.Contains(db.ResidentAuditEvents, x => x.Action == "gate.visitor_checked_out" && x.UnitId == flatA101);
    }

    [Fact]
    public async Task OnlyResidentsOfTheFlatCanDecide_AndOnlyOnce()
    {
        var visit = (await desk.WalkInAsync(WalkIn(flatA101), guard, ct)).Value!;
        Assert.Equal(GateError.NotFound, (await residents.DecideAsync(arjun, visit.Id, true, null, ct)).Error);
        Assert.Equal(GateError.NotFound, (await residents.DecideAsync(pendingResident, visit.Id, true, null, ct)).Error);

        var denied = await residents.DecideAsync(neha, visit.Id, approve: false, "Not expecting anyone", ct);
        Assert.Equal(VisitStatuses.Denied, denied.Value!.Status);
        Assert.Equal("Not expecting anyone", denied.Value.DecisionNote);
        var late = await residents.DecideAsync(priya, visit.Id, approve: true, null, ct);
        Assert.Equal(GateError.Conflict, late.Error);
        Assert.Equal(GateError.Conflict, (await desk.CheckInAsync(visit.Id, In(), guard, ct)).Error);
    }

    [Fact]
    public async Task UnansweredRequestExpires_GuardNeedsPhoneConfirmation()
    {
        var visit = (await desk.WalkInAsync(WalkIn(flatA101), guard, ct)).Value!;
        clock.Now = clock.Now.Add(GateSupport.ApprovalTimeout).AddMinutes(1);
        var pending = await residents.VisitsAsync(priya, pendingOnly: true, 1, 20, ct);
        Assert.Empty(pending.Items);
        Assert.Equal(GateError.Conflict, (await residents.DecideAsync(priya, visit.Id, true, null, ct)).Error);
        var refused = await desk.CheckInAsync(visit.Id, In(), guard, ct);
        Assert.Equal(GateError.Conflict, refused.Error);
        Assert.Contains("confirm by phone", refused.Message);

        var allowed = await desk.CheckInAsync(visit.Id, In(byPhone: true), guard, ct);
        Assert.True(allowed.Ok);
        Assert.Equal("Resident confirmed by phone.", allowed.Value!.DecisionNote);
    }

    [Fact]
    public async Task ParcelLeftAtGate_ResidentSeesCode_GuardDoesNot_CollectNeedsTheCode()
    {
        Assert.Equal(GateError.Invalid, (await desk.WalkInAsync(WalkIn(flatA101, VisitorTypes.Guest, leaveAtGate: true), guard, ct)).Error);
        var parcel = (await desk.WalkInAsync(WalkIn(flatA101, VisitorTypes.Delivery, leaveAtGate: true), guard, ct)).Value!;
        Assert.Equal(VisitStatuses.AtGate, parcel.Status);
        Assert.Null(parcel.CollectionCode);
        var mine = (await residents.VisitsAsync(priya, pendingOnly: true, 1, 20, ct)).Items.Single();
        Assert.Matches("^[0-9]{6}$", mine.CollectionCode!);
        Assert.Contains(db.InternalNotifications, x => x.RecipientUserId == priya && x.Message.Contains(mine.CollectionCode!));

        var match = await desk.VerifyCodeAsync(Code(mine.CollectionCode!), ct);
        Assert.Equal("PARCEL", match.Value!.Kind);
        Assert.Null(match.Value.Parcel!.CollectionCode);
        var wrong = mine.CollectionCode == "111111" ? "222222" : "111111";
        Assert.Equal(GateError.Invalid, (await desk.CollectAsync(parcel.Id, Code(wrong), guard, ct)).Error);
        var collected = await desk.CollectAsync(parcel.Id, Code(mine.CollectionCode!), guard, ct);
        Assert.Equal(VisitStatuses.Collected, collected.Value!.Status);
        Assert.Equal(GateError.NotFound, (await desk.VerifyCodeAsync(Code(mine.CollectionCode!), ct)).Error);
    }

    [Fact]
    public async Task PreApprovedPass_WorksOnlyInsideItsWindowAndEntryLimit()
    {
        var request = new PassRequest
        {
            UnitId = flatA101,
            VisitorType = VisitorTypes.Guest,
            VisitorName = "Meera",
            ValidFrom = clock.Now.AddHours(1),
            ValidUntil = clock.Now.AddHours(5),
            MaxEntries = 1,
        };
        Assert.Equal(GateError.NotFound, (await residents.CreatePassAsync(arjun, request, ct)).Error);
        var pass = (await residents.CreatePassAsync(priya, request, ct)).Value!;
        Assert.Equal(PassStatuses.Upcoming, pass.Status);

        var early = await desk.VerifyCodeAsync(Code(pass.Code), ct);
        Assert.Equal(GateError.Conflict, early.Error);
        clock.Now = clock.Now.AddHours(2);
        var match = await desk.VerifyCodeAsync(Code(pass.Code), ct);
        Assert.Equal("PASS", match.Value!.Kind);
        var entry = await desk.PassCheckInAsync(
            pass.Id,
            new()
            {
                OrganizationId = org,
                CommunityId = community,
                GuestCount = 2,
            },
            guard,
            ct
        );
        Assert.Equal(VisitStatuses.CheckedIn, entry.Value!.Status);
        Assert.Equal(VisitSources.PreApproved, entry.Value.Source);
        Assert.Contains("GATE_VISITOR_ENTERED", NotificationsFor(neha));

        Assert.Equal(GateError.Conflict, (await desk.VerifyCodeAsync(Code(pass.Code), ct)).Error);
        Assert.Equal(
            GateError.Conflict,
            (await desk.PassCheckInAsync(pass.Id, new() { OrganizationId = org, CommunityId = community }, guard, ct)).Error
        );
        Assert.Equal(PassStatuses.Used, (await residents.PassesAsync(priya, 1, 20, ct)).Items.Single().Status);
    }

    [Fact]
    public async Task PassValidation_AndCancellation()
    {
        PassRequest Make(DateTimeOffset from, DateTimeOffset until) =>
            new()
            {
                UnitId = flatB202,
                VisitorName = "Cab",
                VisitorType = VisitorTypes.Cab,
                ValidFrom = from,
                ValidUntil = until,
                MaxEntries = 3,
            };
        Assert.Equal(GateError.Invalid, (await residents.CreatePassAsync(arjun, Make(clock.Now, clock.Now), ct)).Error);
        Assert.Equal(
            GateError.Invalid,
            (await residents.CreatePassAsync(arjun, Make(clock.Now.AddDays(-2), clock.Now.AddDays(-1)), ct)).Error
        );
        Assert.Equal(GateError.Invalid, (await residents.CreatePassAsync(arjun, Make(clock.Now, clock.Now.AddDays(40)), ct)).Error);

        var pass = (await residents.CreatePassAsync(arjun, Make(clock.Now, clock.Now.AddDays(7)), ct)).Value!;
        Assert.Equal(GateError.NotFound, (await residents.CancelPassAsync(priya, pass.Id, ct)).Error);
        Assert.Equal(PassStatuses.Cancelled, (await residents.CancelPassAsync(arjun, pass.Id, ct)).Value!.Status);
        Assert.Equal(GateError.NotFound, (await desk.VerifyCodeAsync(Code(pass.Code), ct)).Error);
    }

    [Fact]
    public async Task DailyHelp_PasscodeCheckInOut_NotifiesEveryFlatTheyWorkFor()
    {
        var added = await residents.AddHelperAsync(
            priya,
            new()
            {
                UnitId = flatA101,
                Name = "Sunita",
                Phone = "+919800000001",
                Category = "maid",
            },
            ct
        );
        Assert.True(added.Ok);
        Assert.Equal("MAID", added.Value!.Category);
        // Same person (same phone) added by another flat: linked, same passcode, no duplicate.
        var linked = await residents.AddHelperAsync(
            arjun,
            new()
            {
                UnitId = flatB202,
                Name = "Sunita M",
                Phone = "+919800000001",
                Category = "MAID",
            },
            ct
        );
        Assert.Equal(added.Value.Passcode, linked.Value!.Passcode);
        Assert.Contains("already works", linked.Message);
        Assert.Equal(1, await db.DailyHelps.CountAsync());
        Assert.Single(linked.Value.Units); // Arjun only sees his own flat
        Assert.Equal(
            GateError.Conflict,
            (
                await residents.AddHelperAsync(
                    priya,
                    new()
                    {
                        UnitId = flatA101,
                        Name = "Sunita",
                        Phone = "+919800000001",
                        Category = "MAID",
                    },
                    ct
                )
            ).Error
        );

        var match = await desk.VerifyCodeAsync(Code(added.Value.Passcode), ct);
        Assert.Equal("DAILY_HELP", match.Value!.Kind);
        var inResult = await desk.HelpAttendanceToggleAsync(added.Value.Id, Scope(), guard, ct);
        Assert.Equal("entered", inResult.Value!.Action);
        Assert.Single((await desk.HelpersInsideAsync(org, community, ct)).Value!);
        Assert.Contains("GATE_HELP_IN", NotificationsFor(priya));
        Assert.Contains("GATE_HELP_IN", NotificationsFor(arjun));
        clock.Now = clock.Now.AddHours(2);
        var outResult = await desk.HelpAttendanceToggleAsync(added.Value.Id, Scope(), guard, ct);
        Assert.Equal("left", outResult.Value!.Action);
        Assert.Empty((await desk.HelpersInsideAsync(org, community, ct)).Value!);
        var history = (await residents.HelperAttendanceAsync(priya, added.Value.Id, 1, 20, ct)).Value!;
        Assert.Equal(TimeSpan.FromHours(2), history.Items.Single().CheckedOutAt - history.Items.Single().CheckedInAt);

        Assert.True((await residents.RemoveHelperAsync(priya, added.Value.Id, flatA101, ct)).Ok);
        Assert.Empty(await residents.HelpersAsync(priya, ct));
        Assert.Single(await residents.HelpersAsync(arjun, ct));
    }

    [Fact]
    public async Task ManagerRegistersDailyHelp_ThenEditsFlats_AndDeactivates()
    {
        AdminDailyHelpRequest Req(params Guid[] units) =>
            new()
            {
                OrganizationId = org,
                CommunityId = community,
                Name = "Ramesh",
                Category = "DRIVER",
                UnitIds = units.ToList(),
            };
        Assert.Equal(GateError.Invalid, (await desk.CreateHelperAsync(Req(Guid.NewGuid()), guard, ct)).Error);
        var created = (await desk.CreateHelperAsync(Req(flatA101), guard, ct)).Value!;
        var updated = (await desk.UpdateHelperAsync(created.Id, Req(flatA101, flatB202), guard, ct)).Value!;
        Assert.Equal(2, updated.Units.Count);
        var moved = (await desk.UpdateHelperAsync(created.Id, Req(flatB202), guard, ct)).Value!;
        Assert.Equal(flatB202, moved.Units.Single().UnitId);
        Assert.Empty(await residents.HelpersAsync(priya, ct));
        Assert.Single(await residents.HelpersAsync(arjun, ct));

        Assert.False((await desk.SetHelperActiveAsync(created.Id, org, community, false, guard, ct)).Value!.IsActive);
        Assert.Equal(GateError.NotFound, (await desk.VerifyCodeAsync(Code(created.Passcode), ct)).Error);
        Assert.Equal(1, (await desk.HelpersAsync(org, community, null, includeInactive: true, 1, 20, ct)).Value!.TotalCount);
        Assert.Equal(0, (await desk.HelpersAsync(org, community, null, includeInactive: false, 1, 20, ct)).Value!.TotalCount);
    }

    [Fact]
    public async Task GeneratedCodesAreSixDigitsAndUniqueInTheCommunity()
    {
        var support = new GateSupport(db, clock);
        var codes = new HashSet<string>();
        for (var i = 0; i < 40; i++)
        {
            var help = (
                await residents.AddHelperAsync(
                    priya,
                    new()
                    {
                        UnitId = flatA101,
                        Name = $"Helper {i}",
                        Category = "OTHER",
                    },
                    ct
                )
            ).Value!;
            Assert.Matches("^[0-9]{6}$", help.Passcode);
            Assert.True(codes.Add(help.Passcode));
        }
        Assert.DoesNotContain(await support.NewCodeAsync(community, ct), codes);
    }

    [Fact]
    public async Task Vehicles_NormalizedUniqueAndSearchableByTheGuard()
    {
        var added = await residents.AddVehicleAsync(
            priya,
            new()
            {
                UnitId = flatA101,
                RegistrationNumber = "mh-12 ab 1234",
                VehicleType = "car",
            },
            ct
        );
        Assert.Equal("MH12AB1234", added.Value!.RegistrationNumber);
        Assert.Equal(
            GateError.Conflict,
            (
                await residents.AddVehicleAsync(
                    arjun,
                    new()
                    {
                        UnitId = flatB202,
                        RegistrationNumber = "MH12AB1234",
                        VehicleType = "CAR",
                    },
                    ct
                )
            ).Error
        );
        var found = (await desk.VehiclesAsync(org, community, "ab 1234", 1, 20, ct)).Value!;
        Assert.Equal("Tower A · A-101", found.Items.Single().UnitLabel);
        Assert.Equal(GateError.NotFound, (await residents.RemoveVehicleAsync(arjun, added.Value.Id, ct)).Error);
        Assert.True((await residents.RemoveVehicleAsync(priya, added.Value.Id, ct)).Ok);
        Assert.Empty((await desk.VehiclesAsync(org, community, "1234", 1, 20, ct)).Value!.Items);
    }

    [Fact]
    public async Task EmergencyAlert_ReachesTheGate_AndTheResidentHearsBack()
    {
        Assert.Equal(GateError.NotFound, (await residents.RaiseAlertAsync(pendingResident, new() { AlertType = "SOS" }, ct)).Error);
        var alert = (await residents.RaiseAlertAsync(neha, new() { AlertType = "medical", Message = "Father fainted" }, ct)).Value!;
        Assert.Equal("MEDICAL", alert.AlertType);
        var open = (await desk.AlertsAsync(org, community, true, 1, 50, ct)).Value!;
        Assert.Equal("Tower A · A-101", open.Items.Single().UnitLabel);

        Assert.Equal(
            AlertStatuses.Acknowledged,
            (await desk.UpdateAlertAsync(alert.Id, Scope(), AlertStatuses.Acknowledged, guard, ct)).Value!.Status
        );
        Assert.Equal(GateError.Conflict, (await desk.UpdateAlertAsync(alert.Id, Scope(), AlertStatuses.Acknowledged, guard, ct)).Error);
        Assert.Equal(
            AlertStatuses.Resolved,
            (await desk.UpdateAlertAsync(alert.Id, Scope(), AlertStatuses.Resolved, guard, ct)).Value!.Status
        );
        Assert.Empty((await desk.AlertsAsync(org, community, true, 1, 50, ct)).Value!.Items);
        Assert.Equal(["GATE_ALERT_ACKNOWLEDGED", "GATE_ALERT_RESOLVED"], NotificationsFor(neha));
    }

    [Fact]
    public async Task GuardOperations_OutsideTheirCommunity_AreRejected()
    {
        var visit = (await desk.WalkInAsync(WalkIn(flatA101), guard, ct)).Value!;
        external.CommunityAccessibleAsync(community, Arg.Any<CancellationToken>()).Returns(false);
        Assert.Equal(GateError.NotFound, (await desk.WalkInAsync(WalkIn(flatA101), guard, ct)).Error);
        Assert.Equal(GateError.NotFound, (await desk.ActiveAsync(org, community, ct)).Error);
        Assert.Equal(GateError.NotFound, (await desk.CheckInAsync(visit.Id, In(true), guard, ct)).Error);
        Assert.Equal(GateError.NotFound, (await desk.VerifyCodeAsync(Code("123456"), ct)).Error);
        Assert.Equal(GateError.NotFound, (await desk.LogAsync(org, community, null, null, null, null, null, 1, 20, ct)).Error);
    }

    [Fact]
    public async Task VisitorLog_FiltersBySearchStatusAndDate()
    {
        await desk.WalkInAsync(WalkIn(flatA101), guard, ct);
        var delivery = WalkIn(flatB202, VisitorTypes.Delivery);
        delivery.VisitorName = "Courier";
        await desk.WalkInAsync(delivery, guard, ct);
        clock.Now = clock.Now.AddDays(1);
        await desk.WalkInAsync(WalkIn(flatB202), guard, ct);

        Assert.Equal(3, (await desk.LogAsync(org, community, null, null, null, null, null, 1, 20, ct)).Value!.TotalCount);
        Assert.Equal(2, (await desk.LogAsync(org, community, null, null, null, null, "B-202", 1, 20, ct)).Value!.TotalCount);
        Assert.Equal(1, (await desk.LogAsync(org, community, null, "delivery", null, null, null, 1, 20, ct)).Value!.TotalCount);
        Assert.Equal(
            1,
            (await desk.LogAsync(org, community, null, null, new DateOnly(2026, 11, 28), null, null, 1, 20, ct)).Value!.TotalCount
        );
        Assert.Equal(
            2,
            (await desk.LogAsync(org, community, null, null, null, new DateOnly(2026, 11, 27), null, 1, 20, ct)).Value!.TotalCount
        );
    }

    [Fact]
    public async Task FullGateWorkflow_PersistsOnlyValuesThatFitTheirColumns()
    {
        var w = WalkIn(flatA101, VisitorTypes.Delivery, leaveAtGate: true);
        w.VisitorName = new string('N', 100);
        w.Company = new string('C', 100);
        w.VisitorPhone = "+911234567890123";
        await desk.WalkInAsync(w, guard, ct);
        var visit = (await desk.WalkInAsync(WalkIn(flatA101), guard, ct)).Value!;
        await residents.DecideAsync(priya, visit.Id, false, new string('R', 500), ct);
        await residents.CreatePassAsync(
            priya,
            new()
            {
                UnitId = flatA101,
                VisitorName = new string('V', 100),
                ValidFrom = clock.Now,
                ValidUntil = clock.Now.AddDays(31),
            },
            ct
        );
        await residents.AddHelperAsync(
            priya,
            new()
            {
                UnitId = flatA101,
                Name = new string('H', 100),
                Phone = "+919999999999",
                Category = "CAR_CLEANER",
            },
            ct
        );
        await residents.AddVehicleAsync(
            priya,
            new()
            {
                UnitId = flatA101,
                RegistrationNumber = new string('9', 20),
                VehicleType = "BIKE",
                Description = new string('D', 100),
            },
            ct
        );
        await residents.RaiseAlertAsync(priya, new() { AlertType = "SECURITY", Message = new string('M', 500) }, ct);

        var problems = new List<string>();
        foreach (var entry in db.ChangeTracker.Entries())
        foreach (var property in entry.Properties.Where(p => p.Metadata.ClrType == typeof(string)))
            if (property.Metadata.GetMaxLength() is { } max && property.CurrentValue is string s && s.Length > max)
                problems.Add($"{entry.Metadata.GetTableName()}.{property.Metadata.GetColumnName()}: {s.Length} > {max}");
        Assert.Empty(problems);
    }
}
