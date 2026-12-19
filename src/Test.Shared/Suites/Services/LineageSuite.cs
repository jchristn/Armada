namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Lineages (AG-2.19): where work joins one, what passes it on, who reads it and when it closes.
    /// </summary>
    public sealed class LineageSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Lineage";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("person_opens_direct_lineage", "A person's dispatch opens a lineage with no executive, at hop and depth 0, with the person on it", TestTags.Positive, DirectAsync),
                Case("run_passes_on", "Work that a run dispatches joins the run's lineage one hop and one level further", TestTags.Positive, RunAsync),
                Case("voyage_passes_on", "A voyage's missions, and a mission added later, share its lineage", TestTags.Positive, VoyageAsync),
                Case("harbor_job_lineage", "A job a person starts on one thing, such as a planning session, finds the open lineage of that thing or opens one", TestTags.Positive, JobAsync),
                Case("objective_is_reused", "Dispatches for one objective share its open lineage and add their people", TestTags.Positive, ObjectiveAsync),
                Case("caused_lineage_keeps_root", "A lineage that a run opens keeps the root and the hop of its cause", TestTags.Positive, CausedAsync),
                Case("unknown_place_counts_from_furthest", "A run whose own place is unknown counts from the furthest point of its lineage", TestTags.Negative, UnknownPlaceAsync),
                Case("closes_and_opens_again", "A lineage closes once its work is finished and quiet, opens again with more work, and is not closed with work left", TestTags.Positive, CloseAsync),
                Case("visibility", "A person reads the lineages that run for them, an admin those of the tenant, another tenant none, and no run closes one", TestTags.Negative, VisibilityAsync),
                Case("named_by_first_mission", "A list and a page name a lineage by its first mission, without the stage, and leave one without missions unnamed", TestTags.Positive, TitleAsync),
                Case("events_carry_lineage", "An event about a mission carries the mission's lineage", TestTags.Positive, EventsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Lineages", cases);
        }

        private static async Task DirectAsync(LineageFixture fx)
        {
            Mission mission = await fx.Admiral.DispatchMissionAsync(fx.Admin, New("direct"));
            AssertStartsWith("lin_", mission.LineageId ?? "");
            AssertEqual(0, mission.Hop);
            AssertEqual(0, mission.LineageDepth);
            Lineage lineage = (await fx.Db.Lineages.ReadAsync(mission.LineageId!))!;
            AssertTrue(lineage.Direct, "direct");
            AssertEqual(lineage.Id, lineage.RootLineageId, "its own root");
            AssertEqual(1L, lineage.MissionCount);
            AssertEqual(Constants.DefaultUserId, lineage.People.Single().UserId);
        }

        private static async Task TitleAsync(LineageFixture fx)
        {
            Mission mission = await fx.Admiral.DispatchMissionAsync(fx.Admin, New("[Architect] [draft] Add partial refunds"));
            LineagePosition place = new LineagePosition { LineageId = mission.LineageId!, Hop = 1, Depth = 1 };
            Lineage caused = await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Trigger, place);
            LineageService service = new LineageService(fx.Db, fx.Lineages);
            List<Lineage> listed = (await service.EnumerateAsync(fx.Admin, new EnumerationQuery(50))).Objects;
            AssertEqual("Add partial refunds", listed.Single(l => l.Id == mission.LineageId).Title);
            AssertNull(listed.Single(l => l.Id == caused.Id).Title, "no mission yet");
            await fx.MissionAsync(caused, fx.Executive, MissionStatusEnum.Pending, 2);
            LineageDetail detail = await service.ReadAsync(fx.Admin, mission.LineageId!);
            AssertEqual("Add partial refunds", detail.Lineage.Title);
            AssertNotNull(detail.Caused.Single().Title, "what it caused is named too");
        }

        private static async Task JobAsync(LineageFixture fx)
        {
            LineageOpening opening = new LineageOpening { TenantId = Constants.DefaultTenantId, RootReference = "pls_job" };
            opening.UserIds.Add(Constants.DefaultUserId);
            Lineage first = await fx.Lineages.FindOrOpenAsync(opening);
            AssertEqual(LineageRootKindEnum.Person, first.RootKind);
            AssertNull(first.RootEmployeeId, "no employee");
            AssertEqual(first.Id, (await fx.Lineages.FindOrOpenAsync(opening)).Id, "the next turn joins it");
            opening.RootReference = "pls_other";
            AssertTrue(first.Id != (await fx.Lineages.FindOrOpenAsync(opening)).Id, "another session has its own");
        }

        private static async Task RunAsync(LineageFixture fx)
        {
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            Mission parent = await fx.MissionAsync(lineage, fx.Executive, MissionStatusEnum.InProgress, 2);
            AuthContext run = new AuthContext { IsAuthenticated = true, TenantId = parent.TenantId, UserId = parent.UserId, MissionId = parent.Id };
            Mission child = await fx.Admiral.DispatchMissionAsync(run, New("child"));
            AssertEqual(lineage.Id, child.LineageId);
            AssertEqual(3, child.Hop);
            AssertEqual(3, child.LineageDepth);
            Lineage after = (await fx.Db.Lineages.ReadAsync(lineage.Id))!;
            AssertEqual(3, after.HighestHop);
            AssertEqual(3, after.GreatestDepth);

            Mission stored = (await fx.Db.Missions.ReadAsync(child.Id))!;
            stored.LineageId = "lin_other";
            stored.Hop = 0;
            await fx.Db.Missions.UpdateAsync(stored);
            stored = (await fx.Db.Missions.ReadAsync(child.Id))!;
            AssertEqual(lineage.Id, stored.LineageId, "no update moves work to another lineage");
            AssertEqual(3, stored.Hop);

            Mission derived = new Mission("rework");
            LineageContext.Inherit(stored, new[] { derived });
            AssertEqual(stored.LineageId, derived.LineageId, "what Armada derives keeps the place");
            AssertEqual(3, derived.Hop);
        }

        private static async Task VoyageAsync(LineageFixture fx)
        {
            Vessel vessel = await fx.Db.Vessels.CreateAsync(new Vessel("lineage", "https://example.invalid/repo.git") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId });
            VoyageCreationRequest request = new VoyageCreationRequest { Title = "voyage", VesselId = vessel.Id };
            request.Missions.Add(new MissionDescription("one", "a"));
            request.Missions.Add(new MissionDescription("two", "b"));
            Voyage voyage = await fx.Admiral.CreateVoyageAsync(fx.Admin, request);
            AssertNotNull(voyage.LineageId);
            List<Mission> missions = await fx.Db.Missions.EnumerateByVoyageAsync(voyage.Id);
            AssertTrue(missions.Count >= 2, "missions");
            AssertTrue(missions.All(m => m.LineageId == voyage.LineageId), "one lineage");
            AssertEqual((long)missions.Count, (await fx.Db.Lineages.ReadAsync(voyage.LineageId!))!.MissionCount);

            Mission later = New("later");
            later.VoyageId = voyage.Id;
            later = await fx.Admiral.DispatchMissionAsync(fx.Admin, later);
            AssertEqual(voyage.LineageId, later.LineageId, "a later mission joins it");
        }

        private static async Task ObjectiveAsync(LineageFixture fx)
        {
            LineageAttachment first = new LineageAttachment { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, ObjectiveId = "obj_one" };
            LineagePosition one = await fx.Lineages.AttachAsync(first);
            LineagePosition again = await fx.Lineages.AttachAsync(first);
            LineagePosition two = await fx.Lineages.AttachAsync(new LineageAttachment { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, ObjectiveId = "obj_two" });
            AssertEqual(one.LineageId, again.LineageId, "the same objective");
            AssertNotEqual(one.LineageId, two.LineageId, "another objective");
            Lineage lineage = (await fx.Db.Lineages.ReadAsync(one.LineageId))!;
            AssertEqual(LineageRootKindEnum.Objective, lineage.RootKind);
            AssertEqual("obj_one", lineage.RootReference);
            AssertEqual(2L, lineage.MissionCount);
            AssertEqual(1, lineage.People.Count, "a person is on it once");
        }

        private static async Task CausedAsync(LineageFixture fx)
        {
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            Lineage caused = await fx.OpenAsync(fx.Other.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = root.Id, Hop = 4, Depth = 2 });
            Lineage last = await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = caused.Id, Hop = 5, Depth = 2 });
            AssertEqual(root.Id, caused.RootLineageId);
            AssertEqual(root.Id, last.RootLineageId, "the first root, however long the chain");
            AssertEqual(caused.Id, last.CausedByLineageId);
            AssertEqual(5, last.HighestHop, "it does not start over");
            LineageTotals totals = await fx.Db.Lineages.ReadTotalsAsync(root.Id);
            AssertEqual(3, totals.Lineages);
            AssertEqual(5, totals.HighestHop);
            LineageDetail detail = await new LineageService(fx.Db, fx.Lineages).ReadAsync(fx.Admin, root.Id);
            AssertEqual(caused.Id, detail.Caused.Single().Id);
        }

        private static async Task UnknownPlaceAsync(LineageFixture fx)
        {
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            await fx.Lineages.CountAsync(new LineagePosition { LineageId = lineage.Id, Hop = 7, Depth = 3 }, 1, 0);
            AuthContext run = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, TurnId = "trn_unknown", LineageId = lineage.Id };
            LineagePosition position = await fx.Lineages.AttachAsync(new LineageAttachment { Caller = run, TenantId = Constants.DefaultTenantId });
            AssertEqual(8, position.Hop);
            AssertEqual(4, position.Depth);

            Lineage release = await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Release, new LineagePosition { LineageId = lineage.Id, Hop = 2, Depth = 1 });
            AuthContext armada = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, LineageId = release.Id };
            for (int stage = 0; stage < 12; stage++) AssertEqual(3, (await fx.Lineages.AttachAsync(new LineageAttachment { Caller = armada, TenantId = Constants.DefaultTenantId })).Hop, "the stages of a release are not handed on");
            run.LineageId = release.Id;
            AssertEqual(4, (await fx.Lineages.AttachAsync(new LineageAttachment { Caller = run, TenantId = Constants.DefaultTenantId })).Hop, "a run in it is");
            AssertNull(await fx.Lineages.PositionOfAsync(fx.Admin), "a person has no place");
        }

        private static async Task CloseAsync(LineageFixture fx)
        {
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            Mission mission = await fx.MissionAsync(lineage);
            fx.Now = fx.Now.AddHours(1);
            await fx.Lineages.SweepAsync();
            AssertEqual(LineageStateEnum.Open, (await fx.Db.Lineages.ReadAsync(lineage.Id))!.State, "work is left");
            await AssertThrowsAsync<InvalidOperationException>(() => new LineageService(fx.Db, fx.Lineages).CloseAsync(fx.Admin, lineage.Id));

            mission.Status = MissionStatusEnum.Complete;
            await fx.Db.Missions.UpdateAsync(mission);
            await fx.Lineages.SweepAsync();
            Lineage closed = (await fx.Db.Lineages.ReadAsync(lineage.Id))!;
            AssertEqual(LineageStateEnum.Closed, closed.State);
            AssertNotNull(closed.ClosedUtc);

            await fx.Lineages.CountAsync(new LineagePosition { LineageId = lineage.Id }, 1, 0);
            AssertEqual(LineageStateEnum.Open, (await fx.Db.Lineages.ReadAsync(lineage.Id))!.State, "more work opens it again");
            AssertEqual(LineageStateEnum.Closed, (await new LineageService(fx.Db, fx.Lineages).CloseAsync(fx.Admin, lineage.Id)).State);
        }

        private static async Task VisibilityAsync(LineageFixture fx)
        {
            LineageService service = new LineageService(fx.Db, fx.Lineages);
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            AuthContext mine = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId };
            AuthContext colleague = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = "usr_other" };
            AuthContext stranger = new AuthContext { IsAuthenticated = true, TenantId = "ten_other", UserId = "usr_stranger", IsTenantAdmin = true };
            AssertEqual(lineage.Id, (await service.ReadAsync(mine, lineage.Id)).Lineage.Id);
            AssertEqual(1L, (await service.EnumerateAsync(mine, new EnumerationQuery())).TotalRecords);
            AssertEqual(1L, (await service.EnumerateAsync(fx.Admin, new EnumerationQuery(), new LineageEnumerateRequest { Status = "open", RootEmployeeId = fx.Executive.Id }.ToCriteria())).TotalRecords);
            foreach (AuthContext caller in new[] { colleague, stranger })
            {
                AssertEqual(0L, (await service.EnumerateAsync(caller, new EnumerationQuery())).TotalRecords);
                await AssertThrowsAsync<KeyNotFoundException>(() => service.ReadAsync(caller, lineage.Id));
                await AssertThrowsAsync<KeyNotFoundException>(() => service.CloseAsync(caller, lineage.Id));
            }

            AuthContext run = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, EmployeeId = fx.Executive.Id };
            await AssertThrowsAsync<PersonOnlyException>(() => service.CloseAsync(run, lineage.Id));
        }

        private static async Task EventsAsync(LineageFixture fx)
        {
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            Mission mission = await fx.MissionAsync(lineage);
            ArmadaEvent raised = await fx.Db.Events.CreateAsync(new ArmadaEvent("mission.note", "note") { TenantId = mission.TenantId, MissionId = mission.Id });
            AssertEqual(lineage.Id, (await fx.Db.Events.ReadAsync(raised.Id))?.LineageId);
        }

        private static Mission New(string title)
        {
            return new Mission(title, "do it") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId };
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<LineageFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
