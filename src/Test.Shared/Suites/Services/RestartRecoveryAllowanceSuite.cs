namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// R17-2.3 to R17-2.6: the recovery owner gives each cause its own allowance. An Admiral restart spends only the
    /// restart allowance, never fails a stage that has restart allowance left, and a reason names the cause that ran out.
    /// </summary>
    public sealed class RestartRecoveryAllowanceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.RestartRecoveryAllowance";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("restart_relaunches_work_whose_other_allowances_are_spent", "An Admiral restart relaunches a stage whose stall, process-exit and relaunch counters are spent, and spends only the restart allowance", async ct =>
            {
                using RestartScenario s = await RestartScenario.CreateAsync(new Mission("restart after stalls")
                {
                    RedispatchAttempts = 10,
                    StallRecoveryAttempts = 3,
                    ModelTimeoutRecoveries = 3,
                    ProcessExitRecoveries = 3
                }).ConfigureAwait(false);
                await s.Admiral.CleanupStaleCaptainsAsync(ct).ConfigureAwait(false);

                Mission after = (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.InProgress, after.Status, "the restart is not the work's fault: " + after.FailureReason);
                AssertEqual(1, s.Launches, "relaunched once in its dock");
                AssertEqual(1, after.AdmiralRestartRecoveries, "the restart allowance is spent");
                AssertEqual(3, after.ModelTimeoutRecoveries, "the model-timeout allowance is untouched");
                AssertEqual(3, after.ProcessExitRecoveries, "the process-exit allowance is untouched");
                AssertEqual(3, after.StallRecoveryAttempts, "the captain's relaunch allowance is untouched");
            }));

            cases.Add(CaseAsync("restart_past_its_allowance_names_the_cause", "A restart past MaxAdmiralRestartRecoveries fails the stage with a reason naming Admiral restarts and the other recoveries", async ct =>
            {
                using RestartScenario s = await RestartScenario.CreateAsync(new Mission("restarted too often")
                {
                    AdmiralRestartRecoveries = 5,
                    ModelTimeoutRecoveries = 1
                }).ConfigureAwait(false);
                await s.Admiral.CleanupStaleCaptainsAsync(ct).ConfigureAwait(false);

                Mission after = (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Failed, after.Status);
                AssertEqual(0, s.Launches, "nothing relaunched");
                AssertEqual("Admiral restarts used up (5 of 5). Model timeouts: 1 of 3.", after.FailureReason);
                AssertFalse(after.FailureReason!.Contains("Restart recovery limit reached", StringComparison.Ordinal), "the old text is gone");
            }));

            cases.Add(CaseAsync("restart_allowance_is_configurable", "MaxAdmiralRestartRecoveries 1 lets the first restart relaunch and fails the second", async ct =>
            {
                using RestartScenario s = await RestartScenario.CreateAsync(new Mission("one restart"), settings => settings.MaxAdmiralRestartRecoveries = 1).ConfigureAwait(false);
                await s.Admiral.CleanupStaleCaptainsAsync(ct).ConfigureAwait(false);
                Mission first = (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.InProgress, first.Status, "first restart relaunches");

                s.Processes.Tracked = _ => false;
                await s.Admiral.CleanupStaleCaptainsAsync(ct).ConfigureAwait(false);
                Mission second = (await s.Db.Missions.ReadAsync(s.Mission.Id, ct).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Failed, second.Status, "second restart is past the allowance");
                AssertStartsWith("Admiral restarts used up (1 of 1)", second.FailureReason!);
            }));

            cases.Add(Case("owner_limits_and_spend_are_per_cause", "Each cause has its own limit and counter; relaunch causes are capped by MaxRecoveryAttempts", () =>
            {
                ArmadaSettings settings = new ArmadaSettings { MaxRecoveryAttempts = 2, MaxModelTimeoutRecoveries = 4, MaxHostLostRecoveries = 1 };
                UnlandedWorkRecovery owner = new UnlandedWorkRecovery(settings);
                AssertEqual(2, owner.Limit(RecoveryCauseEnum.ModelTimeout), "capped by MaxRecoveryAttempts");
                AssertEqual(1, owner.Limit(RecoveryCauseEnum.HostLost));
                AssertEqual(3, owner.Limit(RecoveryCauseEnum.ProcessExit));
                AssertEqual(5, owner.Limit(RecoveryCauseEnum.AdmiralRestart));
                AssertEqual(settings.MaxNoOpRedispatchAttempts, owner.Limit(RecoveryCauseEnum.NoOp));

                Mission mission = new Mission("per cause") { Status = MissionStatusEnum.InProgress, EmployeeName = "Judge" };
                foreach (RecoveryCauseEnum cause in Enum.GetValues<RecoveryCauseEnum>())
                {
                    UnlandedWorkRecovery.Spend(mission, cause);
                    AssertEqual(1, UnlandedWorkRecovery.Used(mission, cause), cause + " counted once");
                }
                UnlandedWorkRecovery.Spend(mission, RecoveryCauseEnum.ModelTimeout);
                WorkRecoveryVerdict verdict = owner.Decide(mission, RecoveryCauseEnum.ModelTimeout, LandingModeEnum.MergeAndPush, "first response over 300 s at 04:28, 04:31");
                AssertEqual(WorkRecoveryActionEnum.Fail, verdict.Action, "a Judge does not tier up");
                AssertEqual("Model timeouts used up (2 of 2: first response over 300 s at 04:28, 04:31). Process exits: 1 of 3. Admiral restarts: 1 of 5. Host losses: 1 of 1. No-op completions: 1 of 1. Unreachable remote employees: 1 of 3.", verdict.Reason);
                AssertTrue(owner.HasAllowance(mission, RecoveryCauseEnum.RemoteUnavailable), "one of three used");
                mission.RemoteUnavailableRecoveries = settings.RemoteEmployees.MaxRecoveries;
                AssertFalse(owner.HasAllowance(mission, RecoveryCauseEnum.RemoteUnavailable), "used up");
                AssertEqual(WorkRecoveryActionEnum.Fail, owner.Decide(mission, RecoveryCauseEnum.RemoteUnavailable, LandingModeEnum.None).Action, "and then the stage fails");

                Mission worker = new Mission("worker") { Status = MissionStatusEnum.InProgress, EmployeeName = "Worker", ModelTimeoutRecoveries = 2 };
                AssertEqual(WorkRecoveryActionEnum.TierUp, owner.Decide(worker, RecoveryCauseEnum.ModelTimeout).Action, "a work stage tiers up");
                AssertEqual(WorkRecoveryActionEnum.Relaunch, owner.Decide(worker, RecoveryCauseEnum.AdmiralRestart).Action, "a restart still relaunches it");
            }));

            cases.Add(Case("lost_landing_past_its_runs_lists_every_cause", "A landing held for using up its runs lists every recovery the mission spent, the no-op ones included", () =>
            {
                ArmadaSettings settings = new ArmadaSettings();
                UnlandedWorkRecovery owner = new UnlandedWorkRecovery(settings);
                Mission mission = new Mission("lost landing") { Status = MissionStatusEnum.WorkProduced, WorkspaceKind = WorkspaceKindEnum.Dock };
                UnlandedWorkRecovery.Spend(mission, RecoveryCauseEnum.NoOp);
                UnlandedWorkRecovery.Spend(mission, RecoveryCauseEnum.AdmiralRestart);
                WorkRecoveryVerdict verdict = owner.DecideLostLanding(mission, LandingModeEnum.MergeAndPush, settings.MergeQueueRequeueLimit);
                AssertEqual(WorkRecoveryActionEnum.HoldForPerson, verdict.Action);
                AssertContains("No-op completions: 1 of", verdict.Reason ?? "");
                AssertContains("Admiral restarts: 1 of", verdict.Reason ?? "");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Recovery allowance per cause", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: body,
                tags: new List<string> { TestTags.Reliability });
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName,
                executeAsync: (CancellationToken ct) => { body(); return Task.CompletedTask; },
                tags: new List<string> { TestTags.Positive });
        }

        #endregion

        #region Private-Types

        private sealed class RestartScenario : IDisposable
        {
            public TestDatabase Database { get; private set; } = null!;

            public DatabaseDriver Db => Database.Driver;

            public AdmiralService Admiral { get; private set; } = null!;

            public TestAgentProcessMonitor Processes { get; } = new TestAgentProcessMonitor();

            public Mission Mission { get; private set; } = null!;

            public int Launches { get; private set; }

            private string _Worktree = "";

            public static async Task<RestartScenario> CreateAsync(Mission template, Action<ArmadaSettings>? configure = null)
            {
                RestartScenario s = new RestartScenario();
                s.Database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                ArmadaSettings settings = new ArmadaSettings();
                settings.DocksDirectory = TestTemp.NewDirectory("restart_allowance_docks");
                settings.ReposDirectory = TestTemp.NewDirectory("restart_allowance_repos");
                configure?.Invoke(settings);
                StubGitService git = new StubGitService();
                IDockService docks = new DockService(logging, s.Db, settings, git);
                CaptainService captains = new CaptainService(logging, s.Db, settings, git, docks);
                captains.OnLaunchAgent = (_, _, _) => Task.FromResult(2000000100 + ++s.Launches);
                s.Admiral = new AdmiralService(logging, s.Db, settings, captains, new MissionService(logging, s.Db, settings, docks, captains),
                    new VoyageService(logging, s.Db), docks, hosts: new AdmiralHosts { Processes = s.Processes });
                s.Processes.Tracked = _ => false;

                Vessel vessel = await s.Db.Vessels.CreateAsync(new Vessel("restart", "https://github.com/test/restart.git")).ConfigureAwait(false);
                s._Worktree = TestTemp.NewDirectory("restart_allowance_dock");
                Dock dock = await s.Db.Docks.CreateAsync(new Dock(vessel.Id) { WorktreePath = s._Worktree, BranchName = "armada/restart" }).ConfigureAwait(false);
                Captain captain = await CaptainAssignmentFixture.CreateAsync(s.Db, new Captain("restart") { State = CaptainStateEnum.Working, ProcessId = 2000000007, RecoveryAttempts = template.StallRecoveryAttempts }).ConfigureAwait(false);
                template.Status = MissionStatusEnum.InProgress;
                template.CaptainId = captain.Id;
                template.ProcessId = captain.ProcessId;
                template.VesselId = vessel.Id;
                template.DockId = dock.Id;
                template.BranchName = dock.BranchName;
                template.StartedUtc = DateTime.UtcNow.AddMinutes(-2);
                s.Mission = await s.Db.Missions.CreateAsync(template).ConfigureAwait(false);
                captain.Assignment = s.Mission;
                await CaptainAssignmentFixture.UpdateAsync(s.Db, captain).ConfigureAwait(false);
                return s;
            }

            public void Dispose()
            {
                Database?.Dispose();
            }
        }

        #endregion
    }
}
