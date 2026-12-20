namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Freezes (AG-2.20): what each scope holds, who places and releases one, what cancel stops, and that nothing is lost.
    /// </summary>
    public sealed class FreezesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Freezes";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("scopes", "Each scope holds its own work and nothing else", TestTags.Positive, ScopesAsync),
                Case("same_root_is_held", "A freeze on one lineage holds every lineage under the same root, also one opened later", TestTags.Positive, SameRootAsync),
                Case("admission_waits_and_starts", "A held mission waits as Frozen, also after a restart, and passes once the freeze is released", TestTags.Positive, AdmissionAsync),
                Case("agent_dispatch_refused", "A run of a frozen lineage cannot dispatch more; a person's dispatch is accepted and waits", TestTags.Negative, DispatchAsync),
                Case("run_left_to_finish", "A run that a freeze leaves to finish keeps its token and can submit, but cannot dispatch; a freeze that cancels ends the token", TestTags.Negative, LeftToFinishAsync),
                Case("preview_writes_nothing", "A preview lists held and running work and places nothing", TestTags.Positive, PreviewAsync),
                Case("cancel_stops_missions", "Cancel stops the running missions under the freeze through the captain's stop, and leaves the others and the queue", TestTags.Positive, CancelAsync),
                Case("unconfirmed_stop_is_retried", "A stop that is not confirmed is reported, keeps its mission, and is tried again", TestTags.Negative, RetryAsync),
                Case("cancel_order", "Runs that start missions stop before the missions, and one failure does not keep the rest running", TestTags.Positive, OrderAsync),
                new TestCaseDescriptor(SuiteId, "check_run_stops_and_is_refused", "Cancel stops a check command that runs, and a frozen tenant starts no other, except for a mission that may finish", ct => CheckRunAsync(), tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "fleet_action_stops_and_is_refused", "Cancel stops a fleet action run, and a frozen tenant starts no other until the release", ct => FleetActionAsync(), tags: new List<string> { TestTags.Positive }),
                Case("who_places", "A manager freezes only below itself, an owner their organization, a person outside it nothing, and only a global admin the server", TestTags.Negative, PlaceAsync),
                Case("who_releases", "No run releases a freeze, a tenant freeze takes a tenant admin and a freeze of the server a global admin", TestTags.Negative, ReleaseAsync),
                Case("office_members_freeze", "A member of an executive's office freezes the executive and anything under it, and nothing outside it", TestTags.Positive, OfficeFreezeAsync),
                Case("approvers_release", "Only the approver set of the frozen scope releases it: the owner, a member who may approve and a tenant admin, not a plain member", TestTags.Negative, ApproversReleaseAsync),
                Case("direct_lineage", "The people a direct lineage runs for freeze and release it, and nobody else but an admin", TestTags.Negative, DirectLineageAsync),
                Case("guard_freeze_takes_a_person", "A freeze that a guard placed is released by a signed-in approver and by no token, an admin's included", TestTags.Negative, GuardFreezeAsync),
                Case("same_freeze_twice", "Placing a freeze that is there returns it, and one that cancels is placed beside one that does not", TestTags.Positive, TwiceAsync),
                Case("input", "A missing or extra scope id, an unknown target and a missing reason are refused", TestTags.Negative, InputAsync),
                Case("other_tenant", "Another tenant neither sees nor releases a freeze, and sees one of the server without its work", TestTags.Negative, OtherTenantAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Freezes", cases);
        }

        private static async Task ScopesAsync(LineageFixture fx)
        {
            Lineage one = await fx.OpenAsync(fx.Executive.Id);
            Lineage two = await fx.OpenAsync(fx.Other.Id);
            await AssertHoldsAsync(fx, FreezeScopeEnum.Employee, fx.Executive.Id, new Expectation(fx.Executive, null, true), new Expectation(fx.Report, null, false), new Expectation(fx.Other, null, false));
            await AssertHoldsAsync(fx, FreezeScopeEnum.Subtree, fx.Executive.Id, new Expectation(fx.Executive, null, true), new Expectation(fx.Report, null, true), new Expectation(fx.Other, null, false), new Expectation(null, one, true), new Expectation(null, two, false));
            await AssertHoldsAsync(fx, FreezeScopeEnum.Lineage, one.Id, new Expectation(fx.Other, one, true), new Expectation(fx.Executive, two, false), new Expectation(fx.Executive, null, false));
            await AssertHoldsAsync(fx, FreezeScopeEnum.Tenant, null, new Expectation(fx.Executive, null, true), new Expectation(null, null, true), new Expectation(fx.Other, two, true));
        }

        private static async Task SameRootAsync(LineageFixture fx)
        {
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            Lineage caused = await fx.OpenAsync(fx.Other.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = root.Id, Hop = 1, Depth = 1 });
            Freeze freeze = (await PlaceAsync(fx, FreezeScopeEnum.Lineage, caused.Id)).Freeze;
            AssertNotNull(await fx.Lineages.Gate.FindHoldAsync(Constants.DefaultTenantId, null, root.Id), "the root, from a freeze below it");
            AssertEqual(LineageStateEnum.Frozen, (await fx.Db.Lineages.ReadAsync(root.Id))!.State);
            await AssertThrowsAsync<FrozenException>(() => fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = root.Id, Hop = 2, Depth = 2 }));
            Freeze second = (await PlaceAsync(fx, FreezeScopeEnum.Lineage, root.Id)).Freeze;
            await fx.Freezes.ReleaseAsync(fx.Admin, freeze.Id, null, "test");
            AssertEqual(LineageStateEnum.Frozen, (await fx.Db.Lineages.ReadAsync(caused.Id))!.State, "the other freeze still holds it");
            await fx.Freezes.ReleaseAsync(fx.Admin, second.Id, null, "test");
            AssertEqual(LineageStateEnum.Open, (await fx.Db.Lineages.ReadAsync(caused.Id))!.State);
            AssertNull(await fx.Lineages.Gate.FindHoldAsync(Constants.DefaultTenantId, null, root.Id));
        }

        private static async Task AdmissionAsync(LineageFixture fx)
        {
            int wakes = 0;
            fx.Freezes.DispatchRequested = () => wakes++;
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            Mission mission = await fx.MissionAsync(lineage, fx.Executive);
            AssertNull((await fx.Missions.Context.MissionAdmissionPipeline.EvaluateReadinessAdmissionAsync(mission, CancellationToken.None)).Blocker, "free");
            Freeze freeze = (await PlaceAsync(fx, FreezeScopeEnum.Lineage, lineage.Id)).Freeze;

            // Another mission service on the same database stands for the Admiral after a restart.
            MissionService restarted = new MissionService(fx.Logging, fx.Db, fx.Settings, new DockService(fx.Logging, fx.Db, fx.Settings, new StubGitService()), fx.Captains);
            foreach (MissionService service in new[] { fx.Missions, restarted })
            {
                MissionAssignmentBlocker blocker = (await service.Context.MissionAdmissionPipeline.EvaluateReadinessAdmissionAsync(mission, CancellationToken.None)).Blocker!;
                AssertEqual(MissionAssignmentBlockerReasonEnum.Frozen, blocker.Reason);
                AssertContains(freeze.Id, blocker.Summary);
                AssertContains("because", blocker.Summary, "the reason is shown");
            }

            AssertEqual(MissionStatusEnum.Pending, (await fx.Db.Missions.ReadAsync(mission.Id))!.Status, "kept");
            Freeze released = await fx.Freezes.ReleaseAsync(fx.Admin, freeze.Id, "fixed", "test client");
            AssertEqual(1, wakes, "the dispatcher is woken");
            AssertEqual(FreezeStateEnum.Released, released.State);
            AssertEqual("fixed", released.ReleaseReason);
            AssertEqual("test client", released.ReleasedFrom);
            AssertEqual(Constants.DefaultUserId, released.ReleasedByUserId);
            AssertNull((await restarted.Context.MissionAdmissionPipeline.EvaluateReadinessAdmissionAsync(mission, CancellationToken.None)).Blocker, "it starts again");
            await fx.Freezes.ReleaseAsync(fx.Admin, freeze.Id, null, "test client");
            AssertEqual(1, wakes, "a second release does nothing");
        }

        private static async Task DispatchAsync(LineageFixture fx)
        {
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            Mission parent = await fx.MissionAsync(lineage, fx.Executive, MissionStatusEnum.InProgress);
            await PlaceAsync(fx, FreezeScopeEnum.Tenant, null);
            AuthContext run = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, MissionId = parent.Id };
            await AssertThrowsAsync<FrozenException>(() => fx.Admiral.DispatchMissionAsync(run, new Mission("child") { TenantId = Constants.DefaultTenantId }));
            AssertEqual(1, (await fx.Db.Missions.EnumerateAsync()).Count, "nothing stored");
            Mission waiting = await fx.Admiral.DispatchMissionAsync(fx.Admin, new Mission("mine") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId });
            AssertEqual(MissionStatusEnum.Pending, waiting.Status);
        }

        private static async Task LeftToFinishAsync(LineageFixture fx)
        {
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            Captain captain = await fx.Db.Captains.CreateAsync(new Captain("finishing") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, State = CaptainStateEnum.Working });
            Mission running = await fx.MissionAsync(lineage, fx.Executive, MissionStatusEnum.InProgress);
            running.CaptainId = captain.Id;
            running = await fx.Db.Missions.UpdateAsync(running);
            FreezeGate gate = new FreezeGate(fx.Db);
            RunTokenService tokens = new RunTokenService(fx.Db, fx.Logging, gate);
            string value = (await tokens.MintForMissionAsync(running, captain, TimeSpan.FromMinutes(10)))!.Value;

            await PlaceAsync(fx, FreezeScopeEnum.Lineage, lineage.Id);
            RunTokenResolution resolved = await tokens.ResolveAsync(value);
            AssertNotNull(resolved.Caller, "the run goes on: " + resolved.Message);
            AuthContext run = resolved.Caller!;
            foreach (string tool in Armada.Server.Mcp.Tools.McpRunScope.FinishTools)
                AssertNull(await Armada.Server.Mcp.Tools.McpRunScope.FindRefusalAsync(gate, run, tool), "it can submit with " + tool);
            AssertNull(await Armada.Server.Mcp.Tools.McpRunScope.FindRefusalAsync(gate, run, "put_artifact"), "it can save what it made");
            AssertEqual(RunTokenResolution.FrozenCode, (await Armada.Server.Mcp.Tools.McpRunScope.FindRefusalAsync(gate, run, "dispatch"))?.Code, "the tool that dispatches is refused");
            await AssertThrowsAsync<FrozenException>(() => fx.Admiral.DispatchMissionAsync(run, new Mission("more") { TenantId = Constants.DefaultTenantId }));
            AssertEqual(MissionStatusEnum.InProgress, (await fx.Db.Missions.ReadAsync(running.Id))!.Status, "the work in hand keeps running");

            await PlaceAsync(fx, FreezeScopeEnum.Lineage, lineage.Id, true);
            AssertEqual(RunTokenResolution.FrozenCode, (await tokens.ResolveAsync(value)).Code, "a freeze that cancels ends the run");
        }

        private static async Task PreviewAsync(LineageFixture fx)
        {
            fx.Freezes.Register(new FreezableMissions(fx.Db, fx.Captains, null, fx.Admiral.LandingHolds));
            await AssertThrowsAsync<InvalidOperationException>(() => { fx.Freezes.Register(new FreezableMissions(fx.Db, fx.Captains, null, fx.Admiral.LandingHolds)); return Task.CompletedTask; });
            Mission waiting = await fx.MissionAsync(null, fx.Executive);
            Mission running = await fx.MissionAsync(null, fx.Report, MissionStatusEnum.InProgress);
            Mission parked = await fx.MissionAsync(null, fx.Executive, MissionStatusEnum.WaitingForApproval);
            await fx.MissionAsync(null, fx.Other);
            await fx.MissionAsync(null, fx.Executive, MissionStatusEnum.Complete);
            FreezePreview preview = await fx.Freezes.PreviewAsync(fx.Admin, new FreezeRequest { Scope = FreezeScopeEnum.Subtree, ScopeId = fx.Executive.Id, Cancel = true });
            AssertTrue(preview.Work.Held.Select(w => w.Id).ToHashSet().SetEquals(new[] { waiting.Id, parked.Id }), "queued work and work that waits for an answer");
            AssertEqual(running.Id, preview.Work.Running.Single().Id);
            AssertEqual(0, (await fx.Db.Freezes.EnumerateActiveAsync(null)).Count);
            AssertEqual(MissionStatusEnum.InProgress, (await fx.Db.Missions.ReadAsync(running.Id))!.Status);

            await PlaceAsync(fx, FreezeScopeEnum.Subtree, fx.Executive.Id);
            Freeze listed = (await fx.Freezes.EnumerateAsync(fx.Admin, new EnumerationQuery(), new FreezeEnumerateRequest { Status = "active" }.ToCriteria())).Objects.Single();
            AssertEqual(2, listed.HeldCount);
            AssertEqual(1, listed.RunningCount);
        }

        private static async Task CancelAsync(LineageFixture fx)
        {
            fx.Freezes.Register(new FreezableMissions(fx.Db, fx.Captains, null, fx.Admiral.LandingHolds));
            List<string> stopped = new List<string>();
            fx.Captains.OnStopAgent = captain => { lock (stopped) stopped.Add(captain.Assignment!.Id!); return Task.CompletedTask; };
            Captain shared = await CaptainAssignmentFixture.CreateAsync(fx.Db, new Captain("shared") { TenantId = Constants.DefaultTenantId, MaxConcurrency = 2 });
            Mission frozen = await RunningAsync(fx, shared, fx.Executive, 4101);
            Mission free = await RunningAsync(fx, shared, fx.Other, 4102);
            Mission queued = await fx.MissionAsync(null, fx.Executive);

            FreezeDetail detail = await PlaceAsync(fx, FreezeScopeEnum.Subtree, fx.Executive.Id, true);
            AssertEqual(0, detail.Failures.Count);
            AssertEqual(0, detail.Work.RunningCount);
            AssertEqual(queued.Id, detail.Work.Held.Single().Id);
            AssertEqual(frozen.Id, stopped.Single(), "only the frozen mission's process");
            Mission after = (await fx.Db.Missions.ReadAsync(frozen.Id))!;
            AssertEqual(MissionStatusEnum.Cancelled, after.Status, "as a recall leaves it");
            AssertContains(detail.Freeze.Id, after.FailureReason ?? "", "the mission says what stopped it");
            AssertEqual(MissionStatusEnum.InProgress, (await fx.Db.Missions.ReadAsync(free.Id))!.Status, "the captain's other mission runs on");
            AssertEqual(free.Id, (await fx.Db.Captains.ReadAsync(shared.Id))!.ActiveMissionIds.Single());
            AssertEqual(MissionStatusEnum.Pending, (await fx.Db.Missions.ReadAsync(queued.Id))!.Status);
        }

        private static async Task RetryAsync(LineageFixture fx)
        {
            fx.Freezes.Register(new FreezableMissions(fx.Db, fx.Captains, null, fx.Admiral.LandingHolds));
            bool confirms = false;
            fx.Captains.OnStopAgent = captain => confirms ? Task.CompletedTask : throw new TimeoutException("no answer");
            Captain captain = await CaptainAssignmentFixture.CreateAsync(fx.Db, new Captain("silent") { TenantId = Constants.DefaultTenantId });
            Mission mission = await RunningAsync(fx, captain, fx.Executive, 4201);
            FreezeDetail detail = await PlaceAsync(fx, FreezeScopeEnum.Tenant, null, true);
            AssertContains(mission.Id, detail.Failures.Single());
            AssertEqual(MissionStatusEnum.InProgress, (await fx.Db.Missions.ReadAsync(mission.Id))!.Status, "never dropped");
            AssertEqual(1, detail.Work.RunningCount);
            confirms = true;
            await fx.Freezes.EnforceAsync();
            AssertEqual(MissionStatusEnum.Cancelled, (await fx.Db.Missions.ReadAsync(mission.Id))!.Status);
        }

        private static async Task OrderAsync(LineageFixture fx)
        {
            List<string> order = new List<string>();
            foreach (FreezableWorkKindEnum kind in new[] { FreezableWorkKindEnum.Mission, FreezableWorkKindEnum.Turn, FreezableWorkKindEnum.BatteryRun, FreezableWorkKindEnum.FleetActionRun })
                fx.Freezes.Register(new RecordingWork(kind, order, kind == FreezableWorkKindEnum.FleetActionRun));
            FreezeDetail detail = await PlaceAsync(fx, FreezeScopeEnum.Tenant, null, true);
            AssertEqual("BatteryRun,FleetActionRun,Turn,Mission", String.Join(",", order));
            AssertEqual(1, detail.Failures.Count);
            AssertContains("FleetActionRun", detail.Failures[0]);
            order.Clear();
            await PlaceAsync(fx, FreezeScopeEnum.Employee, fx.Other.Id);
            AssertEqual(0, order.Count, "without cancel nothing stops");
        }

        private static async Task CheckRunAsync()
        {
            using LineageFixture fx = await LineageFixture.CreateAsync();
            string directory = TestTemp.NewDirectory("freeze_check");
            WorkflowProfileService profiles = new WorkflowProfileService(fx.Db, fx.Logging);
            CheckRunService checks = new CheckRunService(fx.Db, profiles, new VesselReadinessService(fx.Db, profiles, fx.Logging), fx.Logging);
            fx.Freezes.Register(new FreezableCheckRuns(fx.Db, checks));
            Vessel vessel = await fx.Db.Vessels.CreateAsync(new Vessel("freeze-check", "https://example.invalid/check.git") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, WorkingDirectory = directory });
            AuthContext person = AuthorityFixture.AsPerson(fx.Admin);
            Task<CheckRun> running = checks.RunAsync(person, new CheckRunRequest { VesselId = vessel.Id, CommandOverride = OperatingSystem.IsWindows() ? "ping -n 120 127.0.0.1" : "sleep 120" });
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(30));
            FreezeRequest request = new FreezeRequest { Scope = FreezeScopeEnum.Tenant, Cancel = true, Reason = "because" };
            while ((await fx.Freezes.PreviewAsync(fx.Admin, request)).Work.RunningCount == 0 && !running.IsCompleted && !deadline.Passed) await Task.Delay(50);
            Freeze freeze = (await PlaceAsync(fx, FreezeScopeEnum.Tenant, null, true)).Freeze;
            CheckRun stopped = await running.WaitAsync(TimeSpan.FromSeconds(60));
            AssertEqual(CheckRunStatusEnum.Canceled, stopped.Status, stopped.Summary);
            AssertContains(freeze.Id, stopped.Summary ?? "");
            AssertEqual(CheckRunStatusEnum.Canceled, (await fx.Db.CheckRuns.ReadAsync(stopped.Id, null))!.Status, "stored");

            CheckRunRequest another = new CheckRunRequest { VesselId = vessel.Id, CommandOverride = "echo fine" };
            await AssertThrowsAsync<FrozenException>(() => checks.RunAsync(person, another));
            await fx.Freezes.ReleaseAsync(fx.Admin, freeze.Id, null, "test");
            freeze = (await PlaceAsync(fx, FreezeScopeEnum.Tenant, null)).Freeze;
            await AssertThrowsAsync<FrozenException>(() => checks.RunAsync(person, another));
            another.MissionId = (await fx.MissionAsync(null, fx.Executive, MissionStatusEnum.InProgress)).Id;
            AssertEqual(CheckRunStatusEnum.Passed, (await checks.RunAsync(person, another)).Status, "a running mission finishes, with its checks");
        }

        private static async Task FleetActionAsync()
        {
            using FleetActionTestHarness harness = await FleetActionTestHarness.CreateAsync();
            DatabaseDriver db = harness.Db.Driver;
            FreezeService freezes = new FreezeService(db, harness.Logging, new LineageContext(db, harness.Settings, harness.Logging));
            freezes.Register(new FreezableFleetActionRuns(db, harness.Runner));
            List<string> vessels = new List<string> { (await harness.CreateRepoVesselAsync("frozen")).Id };
            FleetActionRun run = await harness.StartCommandAsync("sleep 60", vessels, requiresClean: false);
            FreezeDetail placed = await freezes.PlaceAsync(harness.Admin, new FreezeRequest { Scope = FreezeScopeEnum.Tenant, Cancel = true, Reason = "stop" }, "test");
            AssertEqual(0, placed.Failures.Count);
            FleetActionRun? done = await harness.Runner.WaitForRunAsync(run.Id, 60000);
            AssertEqual(FleetActionRunStatusEnum.Cancelled, done?.Status);
            await AssertThrowsAsync<FrozenException>(() => harness.StartCommandAsync("echo x", vessels, requiresClean: false));
            await freezes.ReleaseAsync(harness.Admin, placed.Freeze.Id, null, "test");
            run = await harness.StartCommandAsync("echo x", vessels, requiresClean: false);
            AssertEqual(FleetActionRunStatusEnum.Completed, (await harness.Runner.WaitForRunAsync(run.Id, 60000))?.Status);
        }

        private static async Task PlaceAsync(LineageFixture fx)
        {
            AuthContext manager = Run(fx.Executive);
            Freeze below = (await fx.Freezes.PlaceAsync(manager, Request(FreezeScopeEnum.Employee, fx.Report.Id), "test")).Freeze;
            AssertEqual(FreezePlacerEnum.Manager, below.PlacedBy);
            AssertEqual(fx.Executive.Id, below.PlacedByEmployeeId);
            foreach (FreezeRequest refused in new[] { Request(FreezeScopeEnum.Employee, fx.Executive.Id), Request(FreezeScopeEnum.Subtree, fx.Other.Id), Request(FreezeScopeEnum.Tenant, null), Request(FreezeScopeEnum.Server, null) })
                await AssertThrowsAsync<UnauthorizedAccessException>(() => fx.Freezes.PlaceAsync(manager, refused, "test"));
            await AssertThrowsAsync<UnauthorizedAccessException>(() => fx.Freezes.PlaceAsync(Run(fx.Report), Request(FreezeScopeEnum.Employee, fx.Executive.Id), "test"));

            AuthContext owner = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = fx.Executive.OwnerUserId, AuthMethod = "Session" };
            AssertEqual(FreezePlacerEnum.Person, (await fx.Freezes.PlaceAsync(owner, Request(FreezeScopeEnum.Subtree, fx.Report.Id), "test")).Freeze.PlacedBy);
            AuthContext person = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = "usr_nobody", AuthMethod = "Session" };
            foreach (FreezeRequest refused in new[] { Request(FreezeScopeEnum.Subtree, fx.Executive.Id), Request(FreezeScopeEnum.Tenant, null) })
                await AssertThrowsAsync<UnauthorizedAccessException>(() => fx.Freezes.PlaceAsync(person, refused, "test"));
            await AssertThrowsAsync<UnauthorizedAccessException>(() => fx.Freezes.PlaceAsync(fx.Admin, Request(FreezeScopeEnum.Server, null), "test"));
            AssertNull((await fx.Freezes.PlaceAsync(Global(), Request(FreezeScopeEnum.Server, null), "test")).Freeze.TenantId);
        }

        private static async Task ReleaseAsync(LineageFixture fx)
        {
            Freeze tenant = (await PlaceAsync(fx, FreezeScopeEnum.Tenant, null)).Freeze;
            Freeze server = (await fx.Freezes.PlaceAsync(Global(), Request(FreezeScopeEnum.Server, null), "test")).Freeze;
            AuthContext run = Run(fx.Executive);
            run.IsTenantAdmin = true;
            await AssertThrowsAsync<PersonOnlyException>(() => fx.Freezes.ReleaseAsync(run, tenant.Id, null, "test"), "a run, whatever its person may do");
            AuthContext ask = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsTenantAdmin = true, ConversationId = "ask_1" };
            await AssertThrowsAsync<PersonOnlyException>(() => fx.Freezes.ReleaseAsync(ask, tenant.Id, null, "test"), "an Ask captain");
            AuthContext person = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, AuthMethod = "Session" };
            await AssertThrowsAsync<UnauthorizedAccessException>(() => fx.Freezes.ReleaseAsync(person, tenant.Id, null, "test"));
            await AssertThrowsAsync<UnauthorizedAccessException>(() => fx.Freezes.ReleaseAsync(fx.Admin, server.Id, null, "test"));
            AssertEqual(2, (await fx.Db.Freezes.EnumerateActiveAsync(null)).Count, "both still hold");
            await fx.Freezes.ReleaseAsync(fx.Admin, tenant.Id, null, "test");
            await fx.Freezes.ReleaseAsync(Global(), server.Id, null, "test");
            AssertEqual(0, (await fx.Db.Freezes.EnumerateActiveAsync(null)).Count);
            List<string> events = (await fx.Db.Events.EnumerateRecentAsync(50)).Select(e => e.EventType).ToList();
            AssertEqual(2, events.Count(e => e == "freeze.placed"));
            AssertEqual(2, events.Count(e => e == "freeze.released"));
        }

        private static async Task OfficeFreezeAsync(LineageFixture fx)
        {
            await OfficeAsync(fx);
            AuthContext member = Person("usr_member");
            Lineage below = await fx.OpenAsync(fx.Report.Id);
            AssertEqual(FreezePlacerEnum.Person, (await fx.Freezes.PlaceAsync(member, Request(FreezeScopeEnum.Employee, fx.Executive.Id), "test")).Freeze.PlacedBy, "the executive itself");
            await fx.Freezes.PlaceAsync(member, Request(FreezeScopeEnum.Subtree, fx.Report.Id), "test");
            await fx.Freezes.PlaceAsync(member, Request(FreezeScopeEnum.Lineage, below.Id), "test");
            AssertEqual(fx.Report.Id, (await fx.Freezes.PreviewAsync(member, Request(FreezeScopeEnum.Employee, fx.Report.Id))).ScopeId, "a preview too");

            Lineage outside = await fx.OpenAsync(fx.Other.Id);
            foreach (FreezeRequest refused in new[] { Request(FreezeScopeEnum.Employee, fx.Other.Id), Request(FreezeScopeEnum.Lineage, outside.Id), Request(FreezeScopeEnum.Tenant, null) })
                await RefusedAsync<UnauthorizedAccessException>(() => fx.Freezes.PlaceAsync(member, refused, "test"), "outside the office: " + refused.Scope);
            UnauthorizedAccessException why = await RefusedAsync<UnauthorizedAccessException>(() => fx.Freezes.PlaceAsync(Person("usr_nobody"), Request(FreezeScopeEnum.Employee, fx.Report.Id), "test"));
            AssertContains("whose office you belong to", why.Message);
            AssertContains("Executive one", why.Message, "names whom to ask");
        }

        private static async Task ApproversReleaseAsync(LineageFixture fx)
        {
            await OfficeAsync(fx);
            AuthContext member = Person("usr_member");
            AuthContext approver = Person("usr_approver");
            AuthContext owner = Person(fx.Executive.OwnerUserId!);
            Freeze first = (await fx.Freezes.PlaceAsync(member, Request(FreezeScopeEnum.Employee, fx.Report.Id), "test")).Freeze;
            UnauthorizedAccessException why = await RefusedAsync<UnauthorizedAccessException>(() => fx.Freezes.ReleaseAsync(member, first.Id, null, "test"), "the member who placed it");
            AssertContains("approvers of Executive one", why.Message);
            AssertEqual(false, first.MayRelease, "placing it gives no right to release it");
            AssertEqual(false, await MayReleaseAsync(fx, member, first.Id));
            AssertEqual(true, await MayReleaseAsync(fx, approver, first.Id));
            AssertEqual(true, await MayReleaseAsync(fx, owner, first.Id));
            AssertEqual(true, (await fx.Freezes.ReadAsync(approver, first.Id)).Freeze.MayRelease);
            await RefusedAsync<UnauthorizedAccessException>(() => fx.Freezes.ReleaseAsync(Person("usr_nobody"), first.Id, null, "test"));
            AssertEqual(FreezeStateEnum.Released, (await fx.Freezes.ReleaseAsync(approver, first.Id, "seen", "test")).State, "a member who may approve");

            Lineage lineage = await fx.OpenAsync(fx.Report.Id);
            Freeze second = (await fx.Freezes.PlaceAsync(member, Request(FreezeScopeEnum.Lineage, lineage.Id), "test")).Freeze;
            AssertEqual(FreezeStateEnum.Released, (await fx.Freezes.ReleaseAsync(owner, second.Id, null, "test")).State, "the owner");
            Freeze third = (await fx.Freezes.PlaceAsync(member, Request(FreezeScopeEnum.Subtree, fx.Executive.Id), "test")).Freeze;
            AssertEqual(FreezeStateEnum.Released, (await fx.Freezes.ReleaseAsync(fx.Admin, third.Id, null, "test")).State, "a tenant admin");

            // The approvers of one office release nothing of another.
            Freeze other = (await fx.Freezes.PlaceAsync(fx.Admin, Request(FreezeScopeEnum.Employee, fx.Other.Id), "test")).Freeze;
            await RefusedAsync<UnauthorizedAccessException>(() => fx.Freezes.ReleaseAsync(approver, other.Id, null, "test"));
            Freeze tenant = (await fx.Freezes.PlaceAsync(fx.Admin, Request(FreezeScopeEnum.Tenant, null), "test")).Freeze;
            AssertContains("tenant admin", (await RefusedAsync<UnauthorizedAccessException>(() => fx.Freezes.ReleaseAsync(owner, tenant.Id, null, "test"))).Message);
        }

        private static async Task DirectLineageAsync(LineageFixture fx)
        {
            Lineage direct = await fx.OpenAsync(null, LineageRootKindEnum.Person);
            AuthContext self = Person(Constants.DefaultUserId);
            AuthContext nobody = Person("usr_nobody");
            await RefusedAsync<UnauthorizedAccessException>(() => fx.Freezes.PlaceAsync(nobody, Request(FreezeScopeEnum.Lineage, direct.Id), "test"));
            Freeze freeze = (await fx.Freezes.PlaceAsync(self, Request(FreezeScopeEnum.Lineage, direct.Id), "test")).Freeze;
            AssertContains("people this lineage runs for", (await RefusedAsync<UnauthorizedAccessException>(() => fx.Freezes.ReleaseAsync(nobody, freeze.Id, null, "test"))).Message);
            AssertEqual(FreezeStateEnum.Released, (await fx.Freezes.ReleaseAsync(self, freeze.Id, null, "test")).State);
        }

        private static async Task<bool?> MayReleaseAsync(LineageFixture fx, AuthContext caller, string id)
        {
            return (await fx.Freezes.EnumerateAsync(caller, new EnumerationQuery())).Objects.Single(f => f.Id == id).MayRelease;
        }

        private static async Task GuardFreezeAsync(LineageFixture fx)
        {
            await OfficeAsync(fx);
            Lineage lineage = await fx.OpenAsync(fx.Report.Id);
            Freeze guard = await fx.Lineages.Freezes.PlaceAsync(new Freeze { TenantId = Constants.DefaultTenantId, Scope = FreezeScopeEnum.Lineage, ScopeId = lineage.Id, Reason = "limit", PlacedBy = FreezePlacerEnum.Guard, Guard = GuardEnum.LineageWork });
            foreach (CredentialKindEnum kind in new[] { CredentialKindEnum.Personal, CredentialKindEnum.Harness })
            {
                AuthContext token = Person(Constants.DefaultUserId, true);
                token.AuthMethod = "Bearer";
                token.CredentialKind = kind;
                PersonOnlyException why = await RefusedAsync<PersonOnlyException>(() => fx.Freezes.ReleaseAsync(token, guard.Id, null, "test"), "a tenant admin's " + kind + " token");
                AssertContains("signed in", why.Message);
                AssertEqual(false, await MayReleaseAsync(fx, token, guard.Id), "the list says so too");
            }

            AssertEqual(true, await MayReleaseAsync(fx, Person(Constants.DefaultUserId, true), guard.Id), "a tenant admin who is signed in");

            await RefusedAsync<UnauthorizedAccessException>(() => fx.Freezes.ReleaseAsync(Person("usr_member"), guard.Id, null, "test"), "a session outside the approver set");
            AssertEqual(1, (await fx.Db.Freezes.EnumerateActiveAsync(null)).Count, "still holds");
            AssertEqual(FreezeStateEnum.Released, (await fx.Freezes.ReleaseAsync(Person("usr_approver"), guard.Id, null, "test")).State, "a signed-in approver");
        }

        // Gives Executive one an office with a member who may not approve and one who may.
        private static async Task OfficeAsync(LineageFixture fx)
        {
            fx.Executive.HasOffice = true;
            await fx.Db.Employees.UpdateAsync(fx.Executive, null, null);
            await fx.Db.OfficeMembers.SetAsync(new OfficeMember { TenantId = Constants.DefaultTenantId, EmployeeId = fx.Executive.Id, UserId = "usr_member", CanApprove = false });
            await fx.Db.OfficeMembers.SetAsync(new OfficeMember { TenantId = Constants.DefaultTenantId, EmployeeId = fx.Executive.Id, UserId = "usr_approver", CanApprove = true });
        }

        // The refusal, of exactly this type: a PersonOnlyException is an UnauthorizedAccessException too.
        private static async Task<T> RefusedAsync<T>(Func<Task> action, string? label = null) where T : Exception
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not AssertionException)
            {
                AssertEqual(typeof(T), ex.GetType(), (label ?? "refusal") + ": " + ex.Message);
                return (T)ex;
            }

            throw new AssertionException((label != null ? label + ": " : "") + "expected " + typeof(T).Name + " but the call went through");
        }

        private static AuthContext Person(string userId, bool tenantAdmin = false)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = userId, IsTenantAdmin = tenantAdmin, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session };
        }

        private static async Task TwiceAsync(LineageFixture fx)
        {
            Freeze first = (await PlaceAsync(fx, FreezeScopeEnum.Tenant, null)).Freeze;
            AssertEqual(first.Id, (await PlaceAsync(fx, FreezeScopeEnum.Tenant, null)).Freeze.Id);
            Freeze cancels = (await PlaceAsync(fx, FreezeScopeEnum.Tenant, null, true)).Freeze;
            AssertNotEqual(first.Id, cancels.Id);
            await fx.Freezes.ReleaseAsync(fx.Admin, cancels.Id, null, "test");
            AssertNotNull(await fx.Lineages.Gate.FindHoldAsync(Constants.DefaultTenantId, null, null), "the first still holds");
        }

        private static async Task InputAsync(LineageFixture fx)
        {
            await AssertThrowsAsync<ArgumentException>(() => fx.Freezes.PlaceAsync(fx.Admin, Request(FreezeScopeEnum.Lineage, null), "test"));
            await AssertThrowsAsync<ArgumentException>(() => fx.Freezes.PlaceAsync(fx.Admin, Request(FreezeScopeEnum.Tenant, fx.Report.Id), "test"));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Freezes.PlaceAsync(fx.Admin, Request(FreezeScopeEnum.Employee, "emp_missing"), "test"));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Freezes.PlaceAsync(fx.Admin, Request(FreezeScopeEnum.Lineage, "lin_missing"), "test"));
            await AssertThrowsAsync<ArgumentException>(() => fx.Freezes.PlaceAsync(fx.Admin, new FreezeRequest { Scope = FreezeScopeEnum.Tenant, Reason = " " }, "test"));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Freezes.ReleaseAsync(fx.Admin, "frz_missing", null, "test"));
            await AssertThrowsAsync<ArgumentException>(() => Task.FromResult(new FreezeEnumerateRequest { Status = "Melted" }.ToCriteria()));
            AssertEqual(0, (await fx.Db.Freezes.EnumerateActiveAsync(null)).Count);
        }

        private static async Task OtherTenantAsync(LineageFixture fx)
        {
            fx.Freezes.Register(new RecordingWork(FreezableWorkKindEnum.Mission, new List<string>(), false));
            Freeze tenant = (await PlaceAsync(fx, FreezeScopeEnum.Tenant, null)).Freeze;
            Freeze server = (await fx.Freezes.PlaceAsync(Global(), Request(FreezeScopeEnum.Server, null), "test")).Freeze;
            AuthContext stranger = new AuthContext { IsAuthenticated = true, TenantId = "ten_other", UserId = "usr_stranger", IsTenantAdmin = true, AuthMethod = "Session" };
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Freezes.ReadAsync(stranger, tenant.Id));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Freezes.ReleaseAsync(stranger, tenant.Id, null, "test"));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Freezes.PlaceAsync(stranger, Request(FreezeScopeEnum.Employee, fx.Report.Id), "test"));
            FreezeDetail seen = await fx.Freezes.ReadAsync(stranger, server.Id);
            AssertEqual(0, seen.Work.RunningCount, "not the work of others");
            Freeze listed = (await fx.Freezes.EnumerateAsync(stranger, new EnumerationQuery())).Objects.Single();
            AssertEqual(server.Id, listed.Id);
            AssertNull(listed.RunningCount);
        }

        private static async Task AssertHoldsAsync(LineageFixture fx, FreezeScopeEnum scope, string? scopeId, params Expectation[] expected)
        {
            Freeze freeze = (await PlaceAsync(fx, scope, scopeId)).Freeze;
            FreezeReach reach = await new FreezeGate(fx.Db).ReachAsync(freeze);
            foreach (Expectation wanted in expected)
            {
                Employee? employee = wanted.Employee;
                Lineage? lineage = wanted.Lineage;
                bool held = wanted.Held;
                string label = scope + " and " + (employee?.Name ?? "nobody") + " in " + (lineage?.Id ?? "no lineage");
                FreezeHold? hold = await fx.Lineages.Gate.FindHoldAsync(Constants.DefaultTenantId, employee?.Id, lineage?.Id);
                AssertEqual(held, hold != null, label);
                if (hold != null) AssertEqual(freeze.Id, hold.FreezeId, label);
                AssertEqual(held, reach.Holds(Constants.DefaultTenantId, employee?.Id, lineage?.Id), "the list agrees: " + label);
            }

            AssertEqual(scope == FreezeScopeEnum.Server, await fx.Lineages.Gate.FindHoldAsync("ten_other", null, null) != null, "another tenant");
            await fx.Freezes.ReleaseAsync(fx.Admin, freeze.Id, null, "test");
        }

        private static async Task<Mission> RunningAsync(LineageFixture fx, Captain captain, Employee employee, int processId)
        {
            Mission mission = await fx.MissionAsync(null, employee);
            AssertTrue(await fx.Db.Captains.TryClaimAsync(captain.Id, mission.Id, null), "claimed");
            mission = (await fx.Db.Missions.ReadAsync(mission.Id))!;
            mission.Status = MissionStatusEnum.InProgress;
            mission.CaptainId = captain.Id;
            mission.ProcessId = processId;
            mission.StartedUtc = DateTime.UtcNow;
            await fx.Db.Missions.UpdateAsync(mission);
            await fx.Db.Captains.TrySetProcessAsync(captain.Id, mission.Id, processId);
            return mission;
        }

        private static Task<FreezeDetail> PlaceAsync(LineageFixture fx, FreezeScopeEnum scope, string? scopeId, bool cancel = false)
        {
            FreezeRequest request = Request(scope, scopeId);
            request.Cancel = cancel;
            return fx.Freezes.PlaceAsync(fx.Admin, request, "test");
        }

        private static FreezeRequest Request(FreezeScopeEnum scope, string? scopeId)
        {
            return new FreezeRequest { Scope = scope, ScopeId = scopeId, Reason = "because" };
        }

        private static AuthContext Run(Employee employee)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, EmployeeId = employee.Id };
        }

        private static AuthContext Global()
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsAdmin = true, AuthMethod = "Session" };
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<LineageFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class Expectation
        {
            internal Employee? Employee { get; }

            internal Lineage? Lineage { get; }

            internal bool Held { get; }

            internal Expectation(Employee? employee, Lineage? lineage, bool held)
            {
                Employee = employee;
                Lineage = lineage;
                Held = held;
            }
        }

        private sealed class RecordingWork : IFreezableWork
        {
            public FreezableWorkKindEnum Kind { get; }

            private readonly List<string> _Order;
            private readonly bool _Fails;

            internal RecordingWork(FreezableWorkKindEnum kind, List<string> order, bool fails)
            {
                Kind = kind;
                _Order = order;
                _Fails = fails;
            }

            public Task<List<FreezableWorkItem>> ListAsync(FreezeReach reach, CancellationToken token = default)
            {
                return Task.FromResult(new List<FreezableWorkItem> { new FreezableWorkItem { Kind = Kind, Id = Kind.ToString(), Running = true } });
            }

            public Task CancelAsync(FreezableWorkItem item, Freeze freeze, CancellationToken token = default)
            {
                _Order.Add(item.Id);
                return _Fails ? throw new InvalidOperationException("no") : Task.CompletedTask;
            }
        }
    }
}
