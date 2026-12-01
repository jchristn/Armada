namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A dock that cannot be provisioned backs off like a failed launch, names its cause in the mission's blocker, and
    /// fails the mission once the same cause repeats MaxIdenticalProvisionFailures times, instead of flapping between
    /// Assigned and Pending forever (found in 1.6.0: a battery fixture vessel placed on a Harbor that could not clone it).
    /// </summary>
    public sealed class ProvisionFailureLimitSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ProvisionFailureLimit";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("first_failure_backs_off_and_names_the_cause", "A provisioning failure sends the mission back to Pending with a LaunchFailing blocker that names the dock failure", async () =>
            {
                using Harness h = await Harness.CreateAsync(8, 1).ConfigureAwait(false);
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel).ConfigureAwait(false), "nothing was assigned");

                Mission stored = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Pending, stored.Status, "one failure is retried");
                MissionAssignmentBlocker blocker = (await h.Service.GetAssignmentBlockerAsync(stored).ConfigureAwait(false))!;
                AssertEqual(MissionAssignmentBlockerReasonEnum.LaunchFailing, blocker.Reason, "not reported as a free captain");
                AssertContains("Dock provisioning failed", blocker.Summary ?? "", "the blocker names the cause");
                AssertNotNull(blocker.UntilUtc, "the blocker says when Armada tries again");
                AssertEqual(0, h.Launches, "no captain started");
            }));

            cases.Add(Case("limit_of_one_fails_on_first_failure", "With MaxIdenticalProvisionFailures 1 the first provisioning failure fails the mission with an Infra reason", async () =>
            {
                using Harness h = await Harness.CreateAsync(1, 1).ConfigureAwait(false);
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel).ConfigureAwait(false));

                Mission stored = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Failed, stored.Status, "a repeated cause is terminal");
                AssertEqual(MissionFailureKindEnum.Infra, stored.FailureKind, "classified as infrastructure, not the model");
                AssertContains("Dock provisioning failed", stored.FailureReason ?? "", "the reason is the provisioning error");
                AssertContains("1 time(s) in a row", stored.FailureReason ?? "", "the reason says it repeated");
                AssertNull(stored.CaptainId, "the captain is released");
                Captain captain = (await h.Db.Captains.ReadAsync(h.Captains[0].Id).ConfigureAwait(false))!;
                AssertEqual(0, captain.ActiveMissionCount, "the captain slot is free again");
            }));

            cases.Add(Case("same_cause_twice_fails_at_limit_two", "With MaxIdenticalProvisionFailures 2 the second identical failure, on an untried captain, fails the mission", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 2).ConfigureAwait(false);
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel).ConfigureAwait(false));
                Mission afterFirst = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Pending, afterFirst.Status, "first failure is retried");

                // Another idle captain that has not failed may try at once despite the backoff; the cause is the same.
                AssertFalse(await h.Service.TryAssignAsync(afterFirst, h.Vessel).ConfigureAwait(false));
                Mission afterSecond = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Failed, afterSecond.Status, "the second identical failure is terminal");
                AssertContains("2 time(s) in a row", afterSecond.FailureReason ?? "");
            }));

            cases.Add(Case("zero_disables_the_limit", "MaxIdenticalProvisionFailures 0 keeps retrying", async () =>
            {
                using Harness h = await Harness.CreateAsync(0, 3).ConfigureAwait(false);
                for (int i = 0; i < 3; i++)
                {
                    Mission current = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                    AssertFalse(await h.Service.TryAssignAsync(current, h.Vessel).ConfigureAwait(false));
                }

                AssertEqual(MissionStatusEnum.Pending, (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!.Status);
            }));

            cases.Add(Case("setting_is_clamped", "MaxIdenticalProvisionFailures defaults to 8 and is clamped to [0, 100]", () =>
            {
                ArmadaSettings settings = new ArmadaSettings();
                AssertEqual(8, settings.MaxIdenticalProvisionFailures, "default");
                settings.MaxIdenticalProvisionFailures = -3;
                AssertEqual(0, settings.MaxIdenticalProvisionFailures, "lower bound");
                settings.MaxIdenticalProvisionFailures = 1000;
                AssertEqual(100, settings.MaxIdenticalProvisionFailures, "upper bound");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Dock Provisioning Failure Limit", cases: cases);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: _ => body());
        }

        private sealed class Harness : IDisposable
        {
            internal TestDatabase Fixture { get; private set; } = null!;
            internal DatabaseDriver Db => Fixture.Driver;
            internal ArmadaSettings Settings { get; private set; } = null!;
            internal MissionService Service { get; private set; } = null!;
            internal Vessel Vessel { get; private set; } = null!;
            internal Mission Mission { get; private set; } = null!;
            internal List<Captain> Captains { get; } = new List<Captain>();
            internal int Launches { get; private set; }

            internal static async Task<Harness> CreateAsync(int limit, int captainCount)
            {
                Harness h = new Harness();
                h.Fixture = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                LoggingModule log = new LoggingModule();
                log.Settings.EnableConsole = false;
                h.Settings = new ArmadaSettings
                {
                    DocksDirectory = TestTemp.NewDirectory("provision_limit_docks"),
                    ReposDirectory = TestTemp.NewDirectory("provision_limit_repos"),
                    MaxIdenticalProvisionFailures = limit
                };
                StubGitService git = new StubGitService { ShouldThrowOnWorktree = true };
                DockService docks = new DockService(log, h.Db, h.Settings, git);
                CaptainService captains = new CaptainService(log, h.Db, h.Settings, git, docks);
                captains.OnLaunchAgent = (_, _, _) => { h.Launches++; return Task.FromResult(8001); };
                h.Service = new MissionService(log, h.Db, h.Settings, docks, captains, git: git);
                h.Vessel = await h.Db.Vessels.CreateAsync(new Vessel("provision-limit", "https://example.invalid/repo")).ConfigureAwait(false);
                for (int i = 0; i < captainCount; i++)
                    h.Captains.Add(await h.Db.Captains.CreateAsync(new Captain("provision-limit-" + i)).ConfigureAwait(false));
                h.Mission = await h.Db.Missions.CreateAsync(new Mission("provision limit") { VesselId = h.Vessel.Id }).ConfigureAwait(false);
                h.Mission = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                return h;
            }

            public void Dispose()
            {
                Fixture?.Dispose();
                if (Settings != null)
                {
                    TestTemp.TryDelete(Settings.DocksDirectory);
                    TestTemp.TryDelete(Settings.ReposDirectory);
                }
            }
        }
    }
}
