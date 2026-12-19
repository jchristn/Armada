namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Stage-check failure and orphan recovery must not turn an in-flight resume into completion.
    /// </summary>
    public sealed class StageCheckResumeSafetySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.StageCheckResumeSafety";

        /// <summary>
        /// Build focused regressions for the stage-check/resume race.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(Case("deserialized_checks_block_only_on_confirmed_failure", async () =>
            {
                StageCheckResult failed = JsonSerializer.Deserialize<StageCheckResult>("{\"Status\":\"Failed\"}")!;
                AssertNull(failed.FailureMessage, "minimal input omits the message");
                AssertTrue(failed.IsBlocking, "a confirmed failure blocks without a message");
                foreach (string json in new[] { "{\"Status\":\"CouldNotRun\",\"Reason\":\"TimedOut\"}", "{\"Reason\":\"TimedOut\"}", "{\"FailureMessage\":\"warning\"}" })
                    AssertFalse(JsonSerializer.Deserialize<StageCheckResult>(json)!.IsBlocking, "unverified warnings do not request recovery: " + json);
                AssertFalse(new StageCheckResult().IsBlocking, "default skipped result retains compatibility");
                AssertFalse(new StageCheckResult { Status = StageCheckStatusEnum.Passed }.IsBlocking, "passing result");
                AssertTrue(new StageCheckResult { Status = StageCheckStatusEnum.Failed, FailureMessage = "regression" }.IsBlocking, "explicit failure remains blocking");
                await Task.CompletedTask;
            }));

            cases.Add(Case("timeout_check_never_completes_without_landing", async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                ArmadaSettings settings = new ArmadaSettings { MaxRecoveryAttempts = 2 };
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, db, settings, git);
                CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                MissionService missions = new MissionService(logging, db, settings, docks, captains);
                AdmiralService admiral = new AdmiralService(logging, db, settings, captains, missions, new VoyageService(logging, db), docks);
                FakeHostCommandExecutor commands = new FakeHostCommandExecutor
                {
                    Handler = request => request.Kind == HostCommandKindEnum.CheckRun
                        ? new HostCommandResult { TimedOut = true, ExitCode = -1 }
                        : new HostCommandResult()
                };
                missions.Context.LocalCommands = commands;
                string worktree = TestTemp.NewDirectory("stage_timeout_unverified");
                try
                {
                    Vessel vessel = await db.Vessels.CreateAsync(new Vessel("timeout-unverified", "https://example.invalid/repo.git")).ConfigureAwait(false);
                    await db.WorkflowProfiles.CreateAsync(new WorkflowProfile { Name = "timeout", Scope = WorkflowProfileScopeEnum.Vessel, VesselId = vessel.Id, IsDefault = true, Active = true, BuildCommand = "build-timeout" }).ConfigureAwait(false);
                    Dock dock = await db.Docks.CreateAsync(new Dock(vessel.Id) { WorktreePath = worktree, Active = true }).ConfigureAwait(false);
                    Captain captain = await CaptainAssignmentFixture.CreateAsync(db, new Captain("timeout-unverified", AgentRuntimeEnum.Mux) { State = CaptainStateEnum.Working }).ConfigureAwait(false);
                    Mission mission = await db.Missions.CreateAsync(new Mission("timeout") { CaptainId = captain.Id, VesselId = vessel.Id, DockId = dock.Id, Status = MissionStatusEnum.InProgress, StartedUtc = DateTime.UtcNow, ProcessId = 4343 }).ConfigureAwait(false);
                    captain.Assignment = mission;
                    captain.Assignment ??= new Mission("fixture assignment"); captain.Assignment.DockId = dock.Id;
                    captain.ProcessId = 4343;
                    await CaptainAssignmentFixture.UpdateAsync(db, captain).ConfigureAwait(false);
                    int launches = 0;
                    int landings = 0;
                    captains.OnLaunchAgent = (_, _, _) => { launches++; return Task.FromResult(9001); };
                    // The landing handler declines to land (as when no diff or branch is confirmed).
                    missions.OnMissionComplete = (_, _) => { landings++; return Task.CompletedTask; };
                    await admiral.HandleProcessExitAsync(4343, 0, captain.Id, mission.Id).ConfigureAwait(false);
                    Mission after = (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                    AssertTrue(commands.Requests.Any(r => r.Kind == HostCommandKindEnum.CheckRun && r.Arguments.Contains("build-timeout")), "capture saw the configured check");
                    List<ArmadaEvent> events = await db.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false);
                    StageCheckResult? recorded = StageCheckEvents.Read(events.FirstOrDefault(e => e.EventType == StageCheckEvents.EventType));
                    AssertNotNull(recorded, "the timeout is recorded");
                    AssertEqual(StageCheckStatusEnum.CouldNotRun, recorded!.Status, "a timeout is never recorded as passing");
                    AssertEqual(StageCheckReasonEnum.TimedOut, recorded.Reason);
                    AssertEqual(0, launches, "an unverified check does not resume the captain");
                    AssertNotEqual(MissionStatusEnum.Complete, after.Status, "no Complete without a confirmed landing");
                    AssertNull(after.CompletedUtc, "not completed");
                    AssertNull(after.CommitHash, "no landing evidence was invented");
                    AssertFalse(events.Any(e => e.EventType == "mission.completed"), "no completion event");
                }
                finally { TestTemp.TryDelete(worktree); }
            }));

            cases.Add(Case("failed_check_resume_excludes_orphan_completion", async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                ArmadaSettings settings = new ArmadaSettings { MaxRecoveryAttempts = 2 };
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, db, settings, git);
                CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                MissionService missions = new MissionService(logging, db, settings, docks, captains);
                AdmiralService admiral = new AdmiralService(logging, db, settings, captains, missions, new VoyageService(logging, db), docks);
                FakeHostCommandExecutor commands = new FakeHostCommandExecutor
                {
                    // The head fails and the base commit passes, so the real classifier reports a confirmed regression.
                    Handler = request => request.Kind == HostCommandKindEnum.CheckRun && request.Arguments.Any(a => a.Contains("build-broken", StringComparison.Ordinal))
                        && !request.WorkingDirectory.EndsWith(".base-check", StringComparison.Ordinal)
                        ? new HostCommandResult { ExitCode = 1, StandardOutput = "error CS0001: broken build" }
                        : new HostCommandResult()
                };
                // Inject at the command boundary: the real stage-check implementation still classifies the failure.
                missions.Context.LocalCommands = commands;
                string worktree = TestTemp.NewDirectory("stage_failed_resume");
                settings.LogDirectory = TestTemp.NewDirectory("stage_failed_resume_logs");
                try
                {
                    Vessel vessel = await db.Vessels.CreateAsync(new Vessel("timeout", "https://example.invalid/repo.git")).ConfigureAwait(false);
                    await db.WorkflowProfiles.CreateAsync(new WorkflowProfile { Name = "timeout", Scope = WorkflowProfileScopeEnum.Vessel, VesselId = vessel.Id, IsDefault = true, Active = true, BuildCommand = "build-broken" }).ConfigureAwait(false);
                    Dock dock = await db.Docks.CreateAsync(new Dock(vessel.Id) { WorktreePath = worktree, Active = true }).ConfigureAwait(false);
                    Directory.CreateDirectory(Path.Combine(settings.LogDirectory, "docks"));
                    await File.WriteAllTextAsync(Path.Combine(settings.LogDirectory, "docks", dock.Id + ".start"), "0123456789abcdef0123456789abcdef01234567").ConfigureAwait(false);
                    Captain captain = await CaptainAssignmentFixture.CreateAsync(db, new Captain("timeout", AgentRuntimeEnum.Mux) { State = CaptainStateEnum.Working }).ConfigureAwait(false);
                    Mission mission = await db.Missions.CreateAsync(new Mission("timeout") { CaptainId = captain.Id, VesselId = vessel.Id, DockId = dock.Id, Status = MissionStatusEnum.InProgress, StartedUtc = DateTime.UtcNow, ProcessId = 4242, Mode = MissionModeEnum.Research }).ConfigureAwait(false);
                    captain.Assignment = mission;
                    captain.Assignment ??= new Mission("fixture assignment"); captain.Assignment.DockId = dock.Id;
                    captain.ProcessId = 4242;
                    await CaptainAssignmentFixture.UpdateAsync(db, captain).ConfigureAwait(false);
                    int launches = 0;
                    captains.OnLaunchAgent = async (holder, resumed, _) =>
                    {
                        launches++;
                        // Reproduce a concurrent stale captain release before the new PID has been persisted.
                        holder.Assignment = null;
                        await CaptainAssignmentFixture.UpdateAsync(db, holder).ConfigureAwait(false);
                        Mission snapshot = (await db.Missions.ReadAsync(resumed.Id).ConfigureAwait(false))!;
                        AssertNull(snapshot.ProcessId, "launch is still in flight");
                        await RecoverOrphanAsync(admiral, snapshot).ConfigureAwait(false);
                        Mission during = (await db.Missions.ReadAsync(resumed.Id).ConfigureAwait(false))!;
                        AssertEqual(MissionStatusEnum.InProgress, during.Status, "orphan recovery must not complete a resume");
                        AssertNull(during.CommitHash, "no landing occurred");
                        holder.Assignment = resumed;
                        await CaptainAssignmentFixture.UpdateAsync(db, holder).ConfigureAwait(false);
                        return 8001;
                    };
                    await admiral.HandleProcessExitAsync(4242, 0, captain.Id, mission.Id).ConfigureAwait(false);
                    Mission after = (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                    AssertEqual(1, launches, "exactly one new run");
                    AssertEqual(MissionStatusEnum.InProgress, after.Status, after.FailureReason);
                    AssertEqual(8001, after.ProcessId, "new process attached");
                    AssertContains("CS0001", Armada.Core.Services.MissionNotes.EffectiveDescription(after));
                    AssertTrue(commands.Requests.Any(r => r.Kind == HostCommandKindEnum.CheckRun && r.Arguments.Any(a => a.Contains("build-broken", StringComparison.Ordinal))), "capture saw the configured check");
                    AssertFalse((await db.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false)).Any(e => e.EventType == "mission.orphan_recovered" || e.EventType == "mission.completed"), "no false completion or orphan event");
                    // A stale completion must still be blocked after the resume guard has been released.
                    await missions.HandleCompletionAsync(captain, mission.Id).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.InProgress, (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.Status, "a failed check blocks a stale completion");
                    after.ProcessId = null;
                    await db.Missions.UpdateAsync(after).ConfigureAwait(false);
                    await db.Events.CreateAsync(StageCheckEvents.Build(after, captain, new StageCheckResult { Status = StageCheckStatusEnum.Passed, CheckedUtc = DateTime.UtcNow.AddSeconds(1) })).ConfigureAwait(false);
                    await missions.HandleCompletionAsync(captain, mission.Id).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Complete, (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.Status, "a later passing check permits the existing read-only completion contract");
                }
                finally { TestTemp.TryDelete(worktree); TestTemp.TryDelete(settings.LogDirectory); }
            }));

            foreach (string handoff in new[] { "enqueue", "throw", "silent", "conflict" })
            {
                cases.Add(Case("passed_check_completion_" + handoff, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DatabaseDriver db = testDb.Driver;
                    LoggingModule logging = new LoggingModule();
                    logging.Settings.EnableConsole = false;
                    ArmadaSettings settings = new ArmadaSettings();
                    StubGitService git = new StubGitService();
                    DockService docks = new DockService(logging, db, settings, git);
                    CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                    MissionService missions = new MissionService(logging, db, settings, docks, captains);
                    MergeQueueService queue = new MergeQueueService(logging, db, settings, git);
                    string worktree = TestTemp.NewDirectory("passed_handoff");
                    try
                    {
                        Vessel vessel = await db.Vessels.CreateAsync(new Vessel("passed-handoff", "https://example.invalid/repo.git") { LandingMode = LandingModeEnum.MergeQueue }).ConfigureAwait(false);
                        Dock dock = await db.Docks.CreateAsync(new Dock(vessel.Id) { WorktreePath = worktree, Active = true }).ConfigureAwait(false);
                        Captain captain = await CaptainAssignmentFixture.CreateAsync(db, new Captain("passed", AgentRuntimeEnum.Mux)).ConfigureAwait(false);
                        Mission mission = await db.Missions.CreateAsync(new Mission("passed")
                        {
                            VesselId = vessel.Id, CaptainId = captain.Id, DockId = dock.Id, Status = MissionStatusEnum.InProgress,
                            BranchName = "work", DiffSnapshot = "diff --git a/work.txt b/work.txt\n+work", CommitHash = "abc123"
                        }).ConfigureAwait(false);
                        await db.Events.CreateAsync(StageCheckEvents.Build(mission, captain,
                            JsonSerializer.Deserialize<StageCheckResult>("{\"Status\":\"Passed\"}")!)).ConfigureAwait(false);
                        int calls = 0;
                        missions.OnMissionComplete = async (m, _) =>
                        {
                            calls++;
                            if (handoff == "throw") throw new InvalidOperationException("enqueue unavailable");
                            if (handoff == "conflict") throw new GitMergeConflictException("conflict integrating the target", new[] { "work.txt" });
                            if (handoff == "silent") return;
                            await queue.EnqueueAsync(new MergeEntry { MissionId = m.Id, VesselId = vessel.Id, BranchName = "work", TargetBranch = "main" }).ConfigureAwait(false);
                        };
                        await missions.HandleCompletionAsync(captain, mission.Id).ConfigureAwait(false);
                        await missions.HandleCompletionAsync(captain, mission.Id).ConfigureAwait(false);
                        AssertEqual(1, calls, "completion hands off exactly once");
                        Mission stored = (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                        AssertEqual(handoff != "enqueue" ? MissionStatusEnum.LandingFailed : MissionStatusEnum.WorkProduced, stored.Status);
                        AssertEqual(handoff != "enqueue" ? 0 : 1, (await db.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = mission.Id })).Objects.Count);
                        if (handoff == "throw") AssertContains("enqueue unavailable", stored.FailureReason ?? "");
                        // A stranded handoff records what failed: a real merge conflict, otherwise an environment failure.
                        if (handoff != "enqueue")
                            AssertEqual(handoff == "conflict" ? MissionFailureKindEnum.LandingConflict : MissionFailureKindEnum.Infra, stored.FailureKind, handoff);
                    }
                    finally { TestTemp.TryDelete(worktree); }
                }));
            }

            foreach (string scenario in new[] { "missing", "queued", "fresh", "manual", "blocked", "override", "default", "skipped", "review", "readonly", "dependent", "unchecked", "full" })
            {
                cases.Add(Case("passed_check_merge_handoff_" + scenario, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DatabaseDriver db = testDb.Driver;
                    LoggingModule logging = new LoggingModule();
                    logging.Settings.EnableConsole = false;
                    ArmadaSettings settings = new ArmadaSettings { LandingMode = LandingModeEnum.MergeQueue };
                    StubGitService git = new StubGitService();
                    DockService docks = new DockService(logging, db, settings, git);
                    CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                    MissionService missions = new MissionService(logging, db, settings, docks, captains);
                    AdmiralService admiral = new AdmiralService(logging, db, settings, captains, missions, new VoyageService(logging, db), docks);
                    Vessel vessel = await db.Vessels.CreateAsync(new Vessel("handoff-" + scenario, "https://example.invalid/repo.git")
                    {
                        LandingMode = scenario == "manual" ? LandingModeEnum.None : scenario == "default" ? null : LandingModeEnum.MergeQueue
                    }).ConfigureAwait(false);
                    Voyage voyage = await db.Voyages.CreateAsync(new Voyage("handoff")
                    {
                        LandingMode = scenario == "override" ? LandingModeEnum.None : null
                    }).ConfigureAwait(false);
                    Mission mission = await db.Missions.CreateAsync(new Mission("handoff")
                    {
                        VesselId = vessel.Id, VoyageId = voyage.Id, Status = MissionStatusEnum.WorkProduced,
                        LastUpdateUtc = scenario == "fresh" ? DateTime.UtcNow : DateTime.UtcNow.AddMinutes(-10)
                    }).ConfigureAwait(false);
                    if (scenario == "review" || scenario == "readonly")
                    {
                        mission.RequiresReview = scenario == "review";
                        if (scenario == "readonly") mission.Mode = MissionModeEnum.Research;
                        await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
                    }
                    if (scenario == "dependent") await db.Missions.CreateAsync(new Mission("next")
                    {
                        VoyageId = voyage.Id, DependsOnMissionId = mission.Id, Status = MissionStatusEnum.Pending
                    }).ConfigureAwait(false);
                    Captain captain = new Captain("check", AgentRuntimeEnum.Mux);
                    StageCheckResult check = JsonSerializer.Deserialize<StageCheckResult>(scenario == "blocked"
                        ? "{\"Status\":\"Failed\"}" : scenario == "skipped" ? "{}" : "{\"Status\":\"Passed\"}")!;
                    if (scenario == "full") check = new StageCheckResult
                    {
                        Status = StageCheckStatusEnum.Passed, CheckedUtc = DateTime.UtcNow, DurationMs = 100,
                        Commands = new List<string> { "dotnet build" }
                    };
                    if (scenario != "unchecked") await db.Events.CreateAsync(StageCheckEvents.Build(mission, captain, check)).ConfigureAwait(false);
                    if (scenario == "queued") await db.MergeEntries.CreateAsync(new MergeEntry
                    {
                        MissionId = mission.Id, VesselId = vessel.Id, BranchName = "work", TargetBranch = "main"
                    }).ConfigureAwait(false);
                    for (int i = 0; i < 2; i++)
                        await admiral.Recovery.FlagMissingLandingHandoffsAsync(scenario == "fresh" ? DateTime.UtcNow : DateTime.UtcNow.AddMinutes(10), CancellationToken.None).ConfigureAwait(false);
                    bool flagged = scenario == "missing" || scenario == "default" || scenario == "skipped" || scenario == "full";
                    Mission stored = (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                    AssertEqual(flagged ? MissionStatusEnum.LandingFailed : MissionStatusEnum.WorkProduced, stored.Status, scenario);
                    // A lost handoff is Infra: left kindless it would classify as LandingConflict and be auto-rescued.
                    if (flagged) AssertEqual(MissionFailureKindEnum.Infra, stored.FailureKind, scenario);
                    AssertEqual(flagged ? 1 : 0, (await db.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false))
                        .Count(e => e.EventType == "mission.landing_handoff_missing"), "one persistent flag, no repeated notifications");
                }));
            }

            foreach (bool exhausted in new[] { false, true })
            {
                bool usedUp = exhausted;
                cases.Add(Case("lost_merge_handoff_" + (usedUp ? "requeue_limit_flags" : "is_requeued"), async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DatabaseDriver db = testDb.Driver;
                    LoggingModule logging = new LoggingModule();
                    logging.Settings.EnableConsole = false;
                    ArmadaSettings settings = new ArmadaSettings { LandingMode = LandingModeEnum.MergeQueue, MergeQueueRequeueLimit = 2 };
                    StubGitService git = new StubGitService();
                    DockService docks = new DockService(logging, db, settings, git);
                    CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                    MissionService missions = new MissionService(logging, db, settings, docks, captains);
                    AdmiralService admiral = new AdmiralService(logging, db, settings, captains, missions, new VoyageService(logging, db), docks);
                    Vessel vessel = await db.Vessels.CreateAsync(new Vessel("lost-handoff", "https://example.invalid/repo.git")
                    {
                        LandingMode = LandingModeEnum.MergeQueue, DefaultBranch = "trunk"
                    }).ConfigureAwait(false);
                    Mission mission = await db.Missions.CreateAsync(new Mission("lost handoff")
                    {
                        VesselId = vessel.Id, Status = MissionStatusEnum.WorkProduced, BranchName = "armada/lost",
                        LastUpdateUtc = DateTime.UtcNow.AddMinutes(-10)
                    }).ConfigureAwait(false);
                    await db.Events.CreateAsync(StageCheckEvents.Build(mission, new Captain("check", AgentRuntimeEnum.Mux),
                        new StageCheckResult { Status = StageCheckStatusEnum.Passed, CheckedUtc = DateTime.UtcNow })).ConfigureAwait(false);
                    if (usedUp)
                    {
                        for (int i = 0; i < 2; i++)
                            await db.Events.CreateAsync(new ArmadaEvent(AdmiralService.LandingHandoffRequeuedEventType, "earlier requeue") { MissionId = mission.Id }).ConfigureAwait(false);
                    }

                    await admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), CancellationToken.None).ConfigureAwait(false);

                    Mission stored = (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                    EnumerationResult<MergeEntry> entries = await db.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = mission.Id }).ConfigureAwait(false);
                    if (usedUp)
                    {
                        AssertEqual(MissionStatusEnum.LandingFailed, stored.Status, "flagged once the requeues are used up");
                        AssertEqual(0, entries.Objects.Count, "no further entry");
                        return;
                    }

                    AssertEqual(MissionStatusEnum.WorkProduced, stored.Status, "the mission waits on its new entry");
                    AssertEqual(1, entries.Objects.Count, "one entry enqueued");
                    MergeEntry entry = entries.Objects[0];
                    AssertEqual("armada/lost", entry.BranchName);
                    AssertEqual("trunk", entry.TargetBranch);
                    AssertEqual(MergeStatusEnum.Queued, entry.Status);
                    AssertEqual(1, (await db.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false))
                        .Count(e => e.EventType == AdmiralService.LandingHandoffRequeuedEventType), "the requeue is recorded");
                }));
            }

            foreach (string lostScenario in new[] { "resumed", "dependent", "used_up", "no_hook" })
            {
                string scenario = lostScenario;
                cases.Add(Case("lost_merge_and_push_landing_" + scenario, async () =>
                {
                    // Found in 1.7.0: an Admiral restarted while a MergeAndPush Judge fetched under the vessel lock. The
                    // mission stayed WorkProduced with nothing to land it, holding its voyage open.
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DatabaseDriver db = testDb.Driver;
                    LoggingModule logging = new LoggingModule();
                    logging.Settings.EnableConsole = false;
                    ArmadaSettings settings = new ArmadaSettings { LandingMode = LandingModeEnum.MergeAndPush, MergeQueueRequeueLimit = 2 };
                    StubGitService git = new StubGitService();
                    DockService docks = new DockService(logging, db, settings, git);
                    CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                    MissionService missions = new MissionService(logging, db, settings, docks, captains);
                    List<string> resumed = new List<string>();
                    // "no_hook": no landing host, so a lost landing is flagged instead of run again.
                    TestLandingHost? landingHost = scenario == "no_hook" ? null
                        : new TestLandingHost { ResumeLanding = (id, ct) => { resumed.Add(id); return Task.FromResult(true); } };
                    AdmiralService admiral = new AdmiralService(logging, db, settings, captains, missions, new VoyageService(logging, db), docks,
                        hosts: new AdmiralHosts { Landing = landingHost });
                    Vessel vessel = await db.Vessels.CreateAsync(new Vessel("lost-landing", "https://example.invalid/repo.git")).ConfigureAwait(false);
                    Voyage voyage = await db.Voyages.CreateAsync(new Voyage("lost landing")).ConfigureAwait(false);
                    Mission mission = await db.Missions.CreateAsync(new Mission("judge")
                    {
                        VesselId = vessel.Id, VoyageId = voyage.Id, Status = MissionStatusEnum.WorkProduced, BranchName = "armada/judge",
                        LastUpdateUtc = DateTime.UtcNow.AddMinutes(-10)
                    }).ConfigureAwait(false);
                    if (scenario == "dependent") await db.Missions.CreateAsync(new Mission("next stage")
                    {
                        VoyageId = voyage.Id, DependsOnMissionId = mission.Id, Status = MissionStatusEnum.Pending
                    }).ConfigureAwait(false);
                    await db.Events.CreateAsync(StageCheckEvents.Build(mission, new Captain("check", AgentRuntimeEnum.Mux),
                        new StageCheckResult { Status = StageCheckStatusEnum.Skipped, CheckedUtc = DateTime.UtcNow })).ConfigureAwait(false);
                    if (scenario == "used_up")
                    {
                        for (int i = 0; i < 2; i++)
                            await db.Events.CreateAsync(new ArmadaEvent(AdmiralService.LandingHandoffResumedEventType, "earlier resume") { MissionId = mission.Id }).ConfigureAwait(false);
                    }

                    await admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), CancellationToken.None).ConfigureAwait(false);

                    Mission stored = (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                    int resumeEvents = (await db.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false))
                        .Count(e => e.EventType == AdmiralService.LandingHandoffResumedEventType);
                    if (scenario == "resumed")
                    {
                        AssertEqual(1, resumed.Count, "the landing ran again");
                        AssertEqual(mission.Id, resumed[0]);
                        AssertEqual(1, resumeEvents, "the resume is recorded");
                        AssertEqual(MissionStatusEnum.WorkProduced, stored.Status, "the landing records its own outcome");
                    }
                    else if (scenario == "dependent")
                    {
                        AssertEqual(0, resumed.Count, "a stage that hands off does not land");
                        AssertEqual(MissionStatusEnum.WorkProduced, stored.Status);
                    }
                    else
                    {
                        AssertEqual(0, resumed.Count, "no further landing");
                        AssertEqual(MissionStatusEnum.LandingFailed, stored.Status, "flagged for the operator");
                        AssertEqual(MissionFailureKindEnum.Infra, stored.FailureKind);
                        AssertContains("MergeAndPush landing did not finish", stored.FailureReason ?? "");
                    }
                }));
            }

            cases.Add(Case("unknown_orphan_exit_preserves_unlanded_work", async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                ArmadaSettings settings = new ArmadaSettings();
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, db, settings, git);
                CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                MissionService missions = new MissionService(logging, db, settings, docks, captains);
                AdmiralService admiral = new AdmiralService(logging, db, settings, captains, missions, new VoyageService(logging, db), docks,
                    hosts: new AdmiralHosts { Processes = new TestAgentProcessMonitor { Tracked = pid => pid == 1234 } });
                Captain captain = await CaptainAssignmentFixture.CreateAsync(db, new Captain("moved on")).ConfigureAwait(false);
                foreach (int? processId in new int?[] { null, Int32.MaxValue, 1234 })
                {
                    Mission mission = await db.Missions.CreateAsync(new Mission("unverified orphan") { CaptainId = captain.Id, Status = MissionStatusEnum.InProgress, StartedUtc = DateTime.UtcNow, ProcessId = processId, Mode = MissionModeEnum.Research }).ConfigureAwait(false);
                    await RecoverOrphanAsync(admiral, mission).ConfigureAwait(false);
                    Mission after = (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                    AssertEqual(processId == Int32.MaxValue ? MissionStatusEnum.Pending : MissionStatusEnum.InProgress, after.Status, "an unconfirmed exit cannot complete");
                    AssertNull(after.CompletedUtc, "not completed");
                    AssertNull(after.CommitHash, "no landing evidence");
                    if (processId == Int32.MaxValue) AssertEqual(1, after.ProcessExitRecoveries, "the stage starts again and its allowance says so");
                    Mission stale = after;
                    if (processId == Int32.MaxValue)
                    {
                        after.Status = MissionStatusEnum.InProgress;
                        after.CaptainId = captain.Id;
                        after.StartedUtc = DateTime.UtcNow;
                        after.ProcessId = 1234;
                        await db.Missions.UpdateAsync(after).ConfigureAwait(false);
                        stale = JsonSerializer.Deserialize<Mission>(JsonSerializer.Serialize(after))!;
                        stale.ProcessId = Int32.MaxValue;
                        await RecoverOrphanAsync(admiral, stale).ConfigureAwait(false);
                        AssertEqual(1234, (await db.Missions.ReadAsync(after.Id).ConfigureAwait(false))!.ProcessId, "a stale snapshot cannot claim a newer run");
                    }
                }
            }));

            cases.Add(Case("orphaned_work_is_not_handed_on_unverified", async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                ArmadaSettings settings = new ArmadaSettings();
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, db, settings, git);
                CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                MissionService missions = new MissionService(logging, db, settings, docks, captains);
                AdmiralService admiral = new AdmiralService(logging, db, settings, captains, missions, new VoyageService(logging, db), docks,
                    hosts: new AdmiralHosts { Processes = new TestAgentProcessMonitor { Tracked = _ => false } });
                Captain captain = await CaptainAssignmentFixture.CreateAsync(db, new Captain("moved on")).ConfigureAwait(false);
                foreach (bool allowanceLeft in new[] { true, false })
                {
                    Voyage voyage = await db.Voyages.CreateAsync(new Voyage("orphan") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
                    Mission build = await db.Missions.CreateAsync(new Mission("build") { VoyageId = voyage.Id, Duty = DutyEnum.Build, CaptainId = captain.Id, BranchName = "armada/orphan", Status = MissionStatusEnum.InProgress, StartedUtc = DateTime.UtcNow, ProcessId = Int32.MaxValue, ProcessExitRecoveries = allowanceLeft ? 0 : 100 }).ConfigureAwait(false);
                    Mission judge = await db.Missions.CreateAsync(new Mission("judge") { VoyageId = voyage.Id, Duty = DutyEnum.Judge, DependsOnMissionId = build.Id, Status = MissionStatusEnum.Pending }).ConfigureAwait(false);

                    await RecoverOrphanAsync(admiral, build).ConfigureAwait(false);
                    await missions.RecoverDanglingHandoffsAsync().ConfigureAwait(false);

                    Mission next = (await db.Missions.ReadAsync(judge.Id).ConfigureAwait(false))!;
                    AssertNull(next.BranchName, "work that no check has seen never reaches the next stage");
                    Mission after = (await db.Missions.ReadAsync(build.Id).ConfigureAwait(false))!;
                    AssertEqual(allowanceLeft ? MissionStatusEnum.Pending : MissionStatusEnum.Failed, after.Status);
                    if (!allowanceLeft) AssertContains("used up", after.FailureReason ?? "", "the reason says why it stopped");
                }
            }));

            return new TestSuiteDescriptor(SuiteId, "Stage-check resume safety", cases);
        }

        private static Task RecoverOrphanAsync(AdmiralService service, Mission mission)
        {
            return service.Recovery.RecoverOrphanedMissionAsync(mission, CancellationToken.None);
        }

        private static TestCaseDescriptor Case(string id, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: id, displayName: id, executeAsync: _ => body(), tags: new List<string> { TestTags.Reliability });
        }
    }
}
