namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Settings;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Work that the run of an employee dispatches (AG-2.17 and AG-2.18): who asked for it, the captains it may ever use,
    /// whether it may land, and how much of it runs.
    /// </summary>
    public sealed class DispatchTermsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.DispatchTerms";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Dispatch by an employee", new List<TestCaseDescriptor>
            {
                Case("person_has_no_terms", "Work of a person has no limit and no hold; a conversation's turn acts as its executive", PersonAsync),
                Case("landing_held", "A dispatch without Land holds its landing, for a voyage and for a mission outside one", HeldAsync),
                Case("landing_allowed", "Land for the mode in effect, or OpenPullRequest for pull requests, leaves the landing free", FreeAsync),
                Case("allowed_set", "The captains an employee may choose are written on the voyage and every mission", AllowedSetAsync),
                Case("set_is_a_hard_filter", "No later choice leaves the set: the first assignment waits, the ladder stops and derived work keeps it", FilterAsync),
                Case("own_lineage", "An employee adds missions only to voyages of its own lineage", OwnLineageAsync),
                Case("tools", "create_mission and update_mission refuse another lineage and another voyage", ToolsAsync),
                Case("restart", "A restart by an employee runs under its authority, and a captain a person names lifts the set", RestartAsync),
                Case("usage", "Unfinished work counts toward the parallel limit, a voyage once", UsageAsync),
                Case("parallel_calls", "Two dispatches at once cannot both take the last place", ParallelAsync),
                Case("vessel_by_name", "dispatch takes a vessel's name, judges the id behind it, and says when a name is unknown or used twice", VesselNameAsync),
                Case("source", "A captain the employee named is recorded as its choice", SourceAsync)
            });
        }

        private static async Task PersonAsync(AuthorityFixture fx)
        {
            AdmiralService admiral = Admiral(fx);
            DispatchTerms terms = await Terms(fx).SettleAsync(fx.Admin, null, fx.Vessel1);
            AssertNull(terms.RequestedByEmployeeId);
            AssertNull(terms.AllowedCaptainSetId);
            AssertFalse(terms.LandingHeld, "not held");

            // Since AG-2.14 a conversation's turn acts as its executive, inside the executive's own limits.
            AuthContext conversation = fx.RunOf(fx.Vp);
            conversation.ConversationId = "ath_test";
            AssertEqual(fx.Vp.Id, (await Terms(fx).SettleAsync(conversation, null, fx.Vessel1)).RequestedByEmployeeId);

            Mission mission = await admiral.DispatchMissionAsync(fx.Admin, New(fx, "person"));
            AssertFalse((await fx.Db.Missions.ReadAsync(mission.Id))!.LandingHeld, "not held");
        }

        private static async Task HeldAsync(AuthorityFixture fx)
        {
            AdmiralService admiral = Admiral(fx);
            Voyage voyage = await admiral.CreateVoyageAsync(fx.RunOf(fx.Vp), Request(fx));
            AssertEqual("one,two", String.Join(",", voyage.Assigned!.Select(a => a.Title)), "the answer says who does each mission");
            voyage = (await fx.Db.Voyages.ReadAsync(voyage.Id))!;
            AssertTrue(voyage.LandingHeld, "the voyage");
            AssertEqual(fx.Vp.Id, voyage.RequestedByEmployeeId);
            List<Mission> missions = await fx.Db.Missions.EnumerateByVoyageAsync(voyage.Id);
            AssertTrue(missions.Count >= 2, "missions");
            AssertTrue(missions.All(m => m.LandingHeld && m.RequestedByEmployeeId == fx.Vp.Id), "every mission");
            AssertTrue(missions.All(m => EffectiveLanding.For(m, voyage, fx.Vessel1, new ArmadaSettings()) == LandingModeEnum.None), "it stops where None stops");

            Mission alone = (await fx.Db.Missions.ReadAsync((await admiral.DispatchMissionAsync(fx.RunOf(fx.Vp), New(fx, "alone"))).Id))!;
            AssertTrue(alone.LandingHeld, "a mission outside a voyage");
            AssertEqual(fx.Vp.Id, alone.RequestedByEmployeeId);
            alone.LandingHeld = false;
            alone.RequestedByEmployeeId = null;
            await fx.Db.Missions.UpdateAsync(alone);
            alone = (await fx.Db.Missions.ReadAsync(alone.Id))!;
            AssertTrue(alone.LandingHeld, "no update lifts the hold");
            AssertEqual(fx.Vp.Id, alone.RequestedByEmployeeId);

            // With only a duty Armada chooses, and the answer says over whom; with a name nobody was passed over.
            await fx.Employees.HireAsync(fx.Admin, "Another builder", fx.Vp);
            VoyageCreationRequest chosen = new VoyageCreationRequest { Title = "chosen", VesselId = fx.Vessel1.Id };
            chosen.Missions.Add(new MissionDescription("by duty", "a") { Duty = DutyEnum.General });
            chosen.Missions.Add(new MissionDescription("by name", "b") { Employee = "Director", Duty = DutyEnum.General });
            List<DispatchAssignment> assigned = (await admiral.CreateVoyageAsync(fx.RunOf(fx.Vp), chosen)).Assigned!;
            AssertEqual("Another builder over Director", assigned[0].Employee + " over " + String.Join(",", assigned[0].ChosenOver ?? new List<string>()));
            AssertEqual("Director", assigned[1].Employee);
            AssertNull(assigned[1].ChosenOver, "named");

            fx.Vessel1.LandingMode = LandingModeEnum.None;
            AssertFalse((await Terms(fx).SettleAsync(fx.RunOf(fx.Vp), null, fx.Vessel1)).LandingHeld, "None lands nothing, so nothing is held");
        }

        private static async Task FreeAsync(AuthorityFixture fx)
        {
            DispatchTermsService terms = Terms(fx);
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Land, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id), new AuthorityScope(AuthorityScopeKindEnum.LandingMode, "MergeAndPush"));
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.OpenPullRequest, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, fx.Vessel1.Id));
            fx.Vessel1.LandingMode = LandingModeEnum.MergeAndPush;
            fx.Vessel2.LandingMode = LandingModeEnum.MergeAndPush;
            AssertFalse((await terms.SettleAsync(fx.RunOf(fx.Vp), null, fx.Vessel1)).LandingHeld, "granted");
            AssertTrue((await terms.SettleAsync(fx.RunOf(fx.Vp), null, fx.Vessel2)).LandingHeld, "another vessel");
            AssertTrue((await terms.SettleAsync(fx.RunOf(fx.Vp), new Voyage("v") { LandingMode = LandingModeEnum.LocalMerge }, fx.Vessel1)).LandingHeld, "the voyage's own mode is the one in effect");
            AssertTrue((await terms.SettleAsync(fx.RunOf(fx.Director), null, fx.Vessel1)).LandingHeld, "opening pull requests is not landing");
            fx.Vessel1.LandingMode = LandingModeEnum.PullRequest;
            AssertFalse((await terms.SettleAsync(fx.RunOf(fx.Director), null, fx.Vessel1)).LandingHeld, "pull request");
            AssertTrue((await terms.SettleAsync(fx.RunOf(fx.Director), new Voyage("v") { AutoMergePullRequests = true }, fx.Vessel1)).LandingHeld, "a pull request that merges itself lands");
        }

        private static async Task AllowedSetAsync(AuthorityFixture fx)
        {
            AdmiralService admiral = Admiral(fx);
            Captain mine = await fx.Employees.CaptainAsync("mine");
            await fx.Employees.CaptainAsync("other");
            AssertNull((await Terms(fx).SettleAsync(fx.RunOf(fx.Vp), null, fx.Vessel1)).AllowedCaptainSetId, "without ChooseCaptain the work is routed like any other");
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.ChooseCaptain, null, new AuthorityScope(AuthorityScopeKindEnum.Captain, mine.Id));
            Voyage voyage = (await fx.Db.Voyages.ReadAsync((await admiral.CreateVoyageAsync(fx.RunOf(fx.Vp), Request(fx))).Id))!;
            AssertNotNull(voyage.AllowedCaptainSetId);
            AssertEqual(mine.Id, String.Join(",", await fx.Db.DispatchTerms.ReadSetAsync(voyage.AllowedCaptainSetId!)));
            AssertTrue((await fx.Db.Missions.EnumerateByVoyageAsync(voyage.Id)).All(m => m.AllowedCaptainSetId == voyage.AllowedCaptainSetId), "every mission");
            Mission alone = await admiral.DispatchMissionAsync(fx.RunOf(fx.Vp), New(fx, "alone"));
            AssertEqual(mine.Id, String.Join(",", await fx.Db.DispatchTerms.ReadSetAsync((await fx.Db.Missions.ReadAsync(alone.Id))!.AllowedCaptainSetId!)));
        }

        private static async Task FilterAsync(AuthorityFixture fx)
        {
            AdmiralService admiral = Admiral(fx);
            Captain mine = await fx.Employees.CaptainAsync("mine");
            mine.State = CaptainStateEnum.Stopping;
            mine.Tier = CaptainTierEnum.Economy;
            await fx.Db.Captains.UpdateAsync(mine);
            Captain other = await fx.Employees.CaptainAsync("other");
            other.Tier = CaptainTierEnum.Premium;
            await fx.Db.Captains.UpdateAsync(other);
            Mission mission = New(fx, "limited");
            new DispatchTerms { RequestedByEmployeeId = fx.Vp.Id, AllowedCaptainSetId = await fx.Db.DispatchTerms.CreateSetAsync(EmployeeFixture.TenantA, new[] { mine.Id }) }.ApplyTo(mission);
            mission = await fx.Db.Missions.CreateAsync(mission);
            AssertFalse(await Missions(fx).TryAssignAsync(mission, fx.Vessel1), "the idle captain outside the set is not used");
            AssertNull((await fx.Db.Missions.ReadAsync(mission.Id))!.CaptainId);

            mine.AllowedDuties.Add(DutyEnum.Plan);
            await fx.Db.Captains.UpdateAsync(mine);
            MissionAssignmentBlocker? blocker = await Missions(fx).GetAssignmentBlockerAsync(mission);
            AssertEqual(MissionAssignmentBlockerReasonEnum.NoCaptainInAllowedSet, blocker?.Reason, blocker?.Summary);

            AssertNull(await CaptainTierUpSelector.SelectAsync(fx.Db, mission, mine.Id, new List<Mission>()), "the ladder");
            Mission free = await fx.Db.Missions.CreateAsync(New(fx, "free"));
            AssertEqual(other.Id, (await CaptainTierUpSelector.SelectAsync(fx.Db, free, mine.Id, new List<Mission>()))?.Id, "without a set the ladder goes there");

            Mission derived = New(fx, "rework");
            LineageContext.Inherit(mission, new[] { derived });
            AssertEqual(mission.AllowedCaptainSetId, derived.AllowedCaptainSetId, "rework, rescue and fan-out keep it");
            AssertEqual(fx.Vp.Id, derived.RequestedByEmployeeId);
        }

        private static async Task OwnLineageAsync(AuthorityFixture fx)
        {
            AdmiralService admiral = Admiral(fx);
            Voyage theirs = await admiral.CreateVoyageAsync(fx.Admin, Request(fx));
            AuthContext run = await RunAsync(fx, admiral);
            Voyage own = await admiral.CreateVoyageAsync(run, Request(fx));
            AssertEqual(run.LineageId, own.LineageId);
            Mission joined = New(fx, "joins");
            joined.VoyageId = own.Id;
            AssertEqual(own.Id, (await admiral.DispatchMissionAsync(run, joined)).VoyageId);
            Mission stranger = New(fx, "stranger");
            stranger.VoyageId = theirs.Id;
            await AssertThrowsAsync<UnauthorizedAccessException>(() => admiral.DispatchMissionAsync(run, stranger));
            AssertNull(await fx.Db.Missions.ReadAsync(stranger.Id), "nothing is stored");
        }

        private static async Task ToolsAsync(AuthorityFixture fx)
        {
            AdmiralService admiral = Admiral(fx);
            Dictionary<string, Func<JsonElement?, Task<object>>> tools = new Dictionary<string, Func<JsonElement?, Task<object>>>();
            McpMissionTools.Register((name, description, schema, handler) => tools[name] = handler, fx.Db, admiral, new ArmadaSettings(), new StubGitService(), null, Missions(fx));
            Voyage theirs = await admiral.CreateVoyageAsync(fx.Admin, Request(fx));
            Mission foreign = (await fx.Db.Missions.EnumerateByVoyageAsync(theirs.Id)).First();
            AuthContext run = await RunAsync(fx, admiral);
            Voyage own = await admiral.CreateVoyageAsync(run, Request(fx));
            Voyage second = await admiral.CreateVoyageAsync(run, Request(fx));
            Mission mission = (await fx.Db.Missions.EnumerateByVoyageAsync(own.Id)).First();
            async Task<object> CallAsync(string tool, object args)
            {
                using (RpcCallContext.Push(new RpcCallContext(run.UserId, McpCallerClaims.From(run))))
                    return await tools[tool](JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(args)));
            }

            AssertHidden(await CallAsync("create_mission", new { title = "t", description = "d", vesselId = fx.Vessel1.Id, voyageId = theirs.Id }), "another lineage's voyage");
            AssertHidden(await CallAsync("update_mission", new { missionId = foreign.Id, title = "changed" }), "another lineage's mission");
            AssertRefused(await CallAsync("update_mission", new { missionId = mission.Id, voyageId = second.Id }), "another voyage");
            AssertHidden(await CallAsync("update_mission", new { missionId = mission.Id, vesselId = fx.Vessel2.Id }), "another vessel");
            AssertRefused(await CallAsync("update_mission", new { missionId = mission.Id, branchName = "main" }), "another branch");
            object changed = await CallAsync("update_mission", new { missionId = mission.Id, title = "changed" });
            AssertFalse(changed is McpToolError, "its own mission: " + JsonSerializer.Serialize(changed));
            AssertEqual("changed", (await fx.Db.Missions.ReadAsync(mission.Id))!.Title);
            AssertEqual(AuthorityKindEnum.Dispatch, McpToolAuthorizationRegistry.GetOrDefault("update_mission").Authority);
        }

        private static async Task RestartAsync(AuthorityFixture fx)
        {
            AdmiralService admiral = Admiral(fx);
            Captain mine = await fx.Employees.CaptainAsync("mine");
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.ChooseCaptain, null, new AuthorityScope(AuthorityScopeKindEnum.Captain, mine.Id));
            Mission first = await fx.Db.Missions.CreateAsync(New(fx, "first"));
            Voyage voyage = await fx.Db.Voyages.CreateAsync(new Voyage("people's") { TenantId = EmployeeFixture.TenantA });
            first.VoyageId = voyage.Id;
            await fx.Db.Missions.UpdateAsync(first);
            Mission next = New(fx, "next");
            next.VoyageId = voyage.Id;
            next.DependsOnMissionId = first.Id;
            next = await fx.Db.Missions.CreateAsync(next);
            Mission beside = New(fx, "beside");
            beside.VoyageId = voyage.Id;
            beside = await fx.Db.Missions.CreateAsync(beside);
            await Terms(fx).SettleRestartAsync(fx.RunOf(fx.Vp), first, null);
            first = (await fx.Db.Missions.ReadAsync(first.Id))!;
            AssertTrue(first.LandingHeld, "the mission");
            AssertNotNull(first.AllowedCaptainSetId);
            AssertTrue((await fx.Db.Missions.ReadAsync(next.Id))!.LandingHeld, "what follows it");
            AssertFalse((await fx.Db.Missions.ReadAsync(beside.Id))!.LandingHeld, "not what runs beside it");

            await Terms(fx).SettleRestartAsync(fx.Admin, first, null);
            AssertNotNull((await fx.Db.Missions.ReadAsync(first.Id))!.AllowedCaptainSetId, "a plain restart keeps the set");
            await Terms(fx).SettleRestartAsync(fx.Admin, first, mine.Id);
            first = (await fx.Db.Missions.ReadAsync(first.Id))!;
            AssertNull(first.AllowedCaptainSetId, "a person chose");
            AssertTrue(first.LandingHeld, "the hold stays");
        }

        private static async Task UsageAsync(AuthorityFixture fx)
        {
            AdmiralService admiral = Admiral(fx);
            RecordedAuthorityUsage usage = new RecordedAuthorityUsage(fx.Db);
            AssertEqual(0, await usage.CountRunningAsync(EmployeeFixture.TenantA, fx.Vp.Id));
            await admiral.CreateVoyageAsync(fx.RunOf(fx.Vp), Request(fx));
            AssertEqual(1, await usage.CountRunningAsync(EmployeeFixture.TenantA, fx.Vp.Id), "a voyage counts once");
            Mission alone = await admiral.DispatchMissionAsync(fx.RunOf(fx.Vp), New(fx, "alone"));
            AssertEqual(2, await usage.CountRunningAsync(EmployeeFixture.TenantA, fx.Vp.Id));
            AssertEqual(0, await usage.CountRunningAsync(EmployeeFixture.TenantA, fx.Director.Id), "another employee");
            alone.Status = MissionStatusEnum.Complete;
            await fx.Db.Missions.UpdateAsync(alone);
            AssertEqual(1, await usage.CountRunningAsync(EmployeeFixture.TenantA, fx.Vp.Id), "finished work");

            fx.Authority.Usage = usage;
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, r => r.ParallelLimit = 1, new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            AssertEqual(AuthorityReasonEnum.LimitReached, (await fx.DispatchAsync(fx.Vp, fx.Vessel1.Id)).Reason);
            string running = JsonSerializer.Serialize(new { missionId = alone.Id });
            AssertEqual(AuthorityReasonEnum.LimitReached, (await fx.EvaluateAsync(fx.Vp, "restart_mission", running)).Reason, "a restart adds work");
            foreach (string tool in new[] { "cancel_mission", "update_mission" })
                AssertEqual(AuthorityOutcomeEnum.Allowed, (await fx.EvaluateAsync(fx.Vp, tool, running)).Outcome, tool + " adds none");
        }

        private static async Task ParallelAsync(AuthorityFixture fx)
        {
            AdmiralService admiral = Admiral(fx);
            fx.Authority.Usage = new RecordedAuthorityUsage(fx.Db);
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Dispatch, r => r.ParallelLimit = 2, new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            McpAuthorityGate gate = new McpAuthorityGate(fx.Db, fx.Authority);
            JsonElement args = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(new { vesselId = fx.Vessel1.Id, title = "t", description = "d" }));
            Func<JsonElement?, Task<object>> dispatch = gate.Wrap("create_mission", async a => await admiral.DispatchMissionAsync(fx.RunOf(fx.Vp), New(fx, "parallel")));
            object[] answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => Task.Run(async () =>
            {
                AuthContext run = fx.RunOf(fx.Vp);
                using (RpcCallContext.Push(new RpcCallContext(run.UserId, McpCallerClaims.From(run)))) return await dispatch(args);
            })));
            AssertEqual(2, answers.Count(a => a is Mission), "exactly the limit ran");
            AssertEqual(4, answers.Count(a => a is McpToolError), "the rest were refused");
        }

        private static async Task VesselNameAsync(AuthorityFixture fx)
        {
            McpAuthorityGate gate = new McpAuthorityGate(fx.Db, fx.Authority);
            List<string> seen = new List<string>();
            Func<JsonElement?, Task<object>> handler = a =>
            {
                seen.Add(a!.Value.GetRawText());
                return Task.FromResult<object>("ran");
            };

            async Task<object> CallAsync(AuthContext caller, string tool, object args)
            {
                using (RpcCallContext.Push(new RpcCallContext(caller.UserId, McpCallerClaims.From(caller))))
                    return await gate.Wrap(tool, handler)(JsonSerializer.SerializeToElement(args));
            }

            AssertEqual("ran", await CallAsync(fx.Admin, "dispatch", new { title = "t", vesselId = "Authority Vessel 1" }));
            AssertContains("\"vesselId\":\"" + fx.Vessel1.Id + "\"", seen[0]);
            await CallAsync(fx.Admin, "list_objectives", new { VesselId = fx.Vessel2.Name });
            AssertContains(fx.Vessel2.Id, seen[1], "property names are read without case, as the tools read them");
            await CallAsync(fx.Admin, "dispatch", new { title = fx.Vessel1.Name, vesselId = fx.Vessel2.Id });
            AssertEqual("{\"title\":\"" + fx.Vessel1.Name + "\",\"vesselId\":\"" + fx.Vessel2.Id + "\"}", seen[2], "an id goes on as it is");

            McpToolError unknown = (McpToolError)await CallAsync(fx.Admin, "dispatch", new { title = "t", vesselId = "tally" });
            AssertEqual(McpToolErrorCodeEnum.NotFound, unknown.ErrorCode);
            AssertContains("\"tally\"", unknown.Error);
            await fx.Db.Vessels.CreateAsync(new Vessel(fx.Vessel1.Name.ToUpperInvariant(), "https://example.com/acme/three") { TenantId = EmployeeFixture.TenantA });
            McpToolError twice = (McpToolError)await CallAsync(fx.Admin, "dispatch", new { title = "t", vesselId = "Authority Vessel 1" });
            AssertEqual(McpToolErrorCodeEnum.InvalidArgument, twice.ErrorCode);
            AssertContains(fx.Vessel1.Id, twice.Error);
            AssertEqual(3, seen.Count, "nothing ran on a guess");
            await CallAsync(fx.Admin, "dispatch", new { title = "t", vesselId = fx.Vessel1.Name });
            AssertContains(fx.Vessel1.Id, seen[3], "the exact name wins");
        }

        private static async Task SourceAsync(AuthorityFixture fx)
        {
            Captain mine = await fx.Employees.CaptainAsync("mine");
            Mission mission = New(fx, "named");
            mission.CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = mine.Id };
            AssertEqual(CaptainTargetSourceEnum.Mission, CaptainTargetResolver.Resolve(mission, null, null, CaptainSelectionStrategyEnum.MostRemainingAllowance).TargetSource, "a person's choice");
            mission.RequestedByEmployeeId = fx.Vp.Id;
            CaptainRoutingResolution resolution = CaptainTargetResolver.Resolve(mission, null, null, CaptainSelectionStrategyEnum.MostRemainingAllowance);
            AssertEqual(CaptainTargetSourceEnum.Executive, resolution.TargetSource);
            AssertEqual(mine.Id, resolution.Target?.CaptainId, "the choice itself is the same");
        }

        // What a run may not see does not exist for it.
        private static void AssertHidden(object answer, string what)
        {
            AssertEqual(McpToolErrorCodeEnum.NotFound, (answer as McpToolError)?.ErrorCode, what + ": " + JsonSerializer.Serialize(answer));
        }

        private static void AssertRefused(object answer, string what)
        {
            AssertEqual(McpToolErrorCodeEnum.Forbidden, (answer as McpToolError)?.ErrorCode, what + ": " + JsonSerializer.Serialize(answer));
        }

        // A run of the VP with a mission, and so a lineage, of its own.
        private static async Task<AuthContext> RunAsync(AuthorityFixture fx, AdmiralService admiral)
        {
            Mission mission = New(fx, "the run");
            mission.EmployeeId = fx.Vp.Id;
            mission = await admiral.DispatchMissionAsync(fx.Admin, mission);
            AuthContext run = fx.RunOf(fx.Vp);
            run.LineageId = mission.LineageId;
            run.MissionId = mission.Id;
            return run;
        }

        private static Mission New(AuthorityFixture fx, string title)
        {
            return new Mission(title, "do it") { TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, VesselId = fx.Vessel1.Id };
        }

        private static VoyageCreationRequest Request(AuthorityFixture fx)
        {
            VoyageCreationRequest request = new VoyageCreationRequest { Title = "voyage", VesselId = fx.Vessel1.Id };
            request.Missions.Add(new MissionDescription("one", "a"));
            request.Missions.Add(new MissionDescription("two", "b"));
            return request;
        }

        private static DispatchTermsService Terms(AuthorityFixture fx)
        {
            return new DispatchTermsService(fx.Db, new ArmadaSettings());
        }

        private static MissionService Missions(AuthorityFixture fx)
        {
            LoggingModule logging = BlackBoxTestKit.Logging();
            ArmadaSettings settings = new ArmadaSettings();
            StubGitService git = new StubGitService();
            DockService docks = new DockService(logging, fx.Db, settings, git);
            return new MissionService(logging, fx.Db, settings, docks, new CaptainService(logging, fx.Db, settings, git, docks));
        }

        private static AdmiralService Admiral(AuthorityFixture fx)
        {
            LoggingModule logging = BlackBoxTestKit.Logging();
            ArmadaSettings settings = new ArmadaSettings();
            StubGitService git = new StubGitService();
            DockService docks = new DockService(logging, fx.Db, settings, git);
            CaptainService captains = new CaptainService(logging, fx.Db, settings, git, docks);
            return new AdmiralService(logging, fx.Db, settings, captains, new MissionService(logging, fx.Db, settings, docks, captains), new VoyageService(logging, fx.Db), docks);
        }

        private static TestCaseDescriptor Case(string id, string name, Func<AuthorityFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                fx.Vessel1.UserId = fx.Admin.UserId;
                await fx.Db.Vessels.UpdateAsync(fx.Vessel1, ct).ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { TestTags.Positive });
        }
    }
}
