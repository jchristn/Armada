namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.17: the captains an employee was given are a hard filter on every choice made for its work later on: the first
    /// assignment, a tier-up, and a recovery (a reroute of a slow stage, a stage sent back to routing, and the rescue of a
    /// stage whose check failed). In every case a stronger, idle captain outside the set is there to be taken.
    /// </summary>
    public sealed class AllowedCaptainSetSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.AllowedCaptainSet";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Allowed captain set", new List<TestCaseDescriptor>
            {
                Case("first_assignment", "The first assignment takes a captain of the set and never the idle one outside it", FirstAssignmentAsync),
                Case("named_captain_outside", "A captain named on the mission that is not in the set is not used", NamedOutsideAsync),
                Case("waits_with_its_reason", "When no captain of the set can take the work it waits with NoCaptainInAllowedSet", WaitsAsync),
                Case("tier_up", "A tier-up climbs to a stronger captain of the set, and stops when only one outside it is stronger", TierUpAsync),
                Case("reroute", "A slow stage is rerouted only to another captain of the set", RerouteAsync),
                Case("requeued_after_recovery", "A stage sent back to routing after its captain stopped is assigned inside the set again", RequeueAsync),
                Case("rescue_after_failed_check", "The rescue of a stage whose check failed keeps the set and is routed inside it", RescueAsync)
            });
        }

        private static async Task FirstAssignmentAsync(Scene s)
        {
            Mission mission = await s.MissionAsync("first", s.Inside.Id);
            CaptainAdmissionSelection selection = await s.SelectAsync(mission);
            AssertEqual(s.Inside.Id, selection.Selected?.Id, "the captain of the set");
            AssertFalse(selection.Visible.Any(c => c.Id == s.Outside.Id), "the captain outside is not even considered");

            Mission free = await s.MissionAsync("free", null);
            AssertNotNull((await s.SelectAsync(free)).Selected, "without a set the work is routed like any other");
        }

        private static async Task NamedOutsideAsync(Scene s)
        {
            Mission mission = await s.MissionAsync("named", s.Inside.Id);
            mission.RequestedCaptainId = s.Outside.Id;
            mission = await s.Fx.Db.Missions.UpdateAsync(mission);
            CaptainAdmissionSelection selection = await s.SelectAsync(mission);
            AssertFalse(selection.Selected?.Id == s.Outside.Id, "the named captain is outside the set");
        }

        private static async Task WaitsAsync(Scene s)
        {
            // A captain of the set that is busy is waited for, with the reason of its own.
            s.Inside.State = CaptainStateEnum.Stopping;
            await s.Fx.Db.Captains.UpdateAsync(s.Inside);
            Mission mission = await s.MissionAsync("waits", s.Inside.Id);
            AssertNull((await s.SelectAsync(mission)).Selected, "the idle captain outside the set is not used");
            AssertFalse((await s.Missions.GetAssignmentBlockerAsync(mission))?.Reason == MissionAssignmentBlockerReasonEnum.NoCaptainInAllowedSet, "a busy captain of the set is waited for");

            // One that can never take the work leaves nobody.
            s.Inside.State = CaptainStateEnum.Idle;
            s.Inside.AllowedDuties.Add(DutyEnum.Plan);
            await s.Fx.Db.Captains.UpdateAsync(s.Inside);
            AssertNull((await s.SelectAsync(mission)).Selected, "the captain of the set may not build");
            MissionAssignmentBlocker? blocker = await s.Missions.GetAssignmentBlockerAsync(mission);
            AssertEqual(MissionAssignmentBlockerReasonEnum.NoCaptainInAllowedSet, blocker?.Reason, blocker?.Summary);
            AssertTrue(blocker!.Advice.Any(a => a.TargetId == mission.Id), "the advice names the mission to restart");
        }

        private static async Task TierUpAsync(Scene s)
        {
            Captain stronger = await s.CaptainAsync("stronger-inside", CaptainTierEnum.Premium);
            s.Outside.Tier = CaptainTierEnum.Premium;
            await s.Fx.Db.Captains.UpdateAsync(s.Outside);
            Mission mission = await s.MissionAsync("tier up", s.Inside.Id, stronger.Id);
            TierUpChoice? choice = await CaptainTierUpSelector.ChooseAsync(s.Fx.Db, mission, s.Inside.Id, new List<Mission>());
            AssertEqual(stronger.Id, choice?.Captain.Id, "the stronger captain of the set");

            stronger.State = CaptainStateEnum.Stopping;
            await s.Fx.Db.Captains.UpdateAsync(stronger);
            AssertNull(await CaptainTierUpSelector.ChooseAsync(s.Fx.Db, mission, s.Inside.Id, new List<Mission>()), "only the captain outside is stronger, so the ladder stops");
            Mission free = await s.MissionAsync("free", null);
            AssertEqual(s.Outside.Id, (await CaptainTierUpSelector.ChooseAsync(s.Fx.Db, free, s.Inside.Id, new List<Mission>()))?.Captain.Id, "without a set it goes there");
        }

        private static async Task RerouteAsync(Scene s)
        {
            Mission mission = await s.MissionAsync("slow", s.Inside.Id);
            StageRerouteOptions options = await s.Missions.EvaluateRerouteAsync(mission, s.Inside.Id);
            AssertFalse(options.AlternativeEligible, "the only other idle captain is outside the set: " + options.AlternativeCaptainName);

            Captain second = await s.CaptainAsync("second-inside", CaptainTierEnum.Standard);
            mission = await s.MissionAsync("slow again", s.Inside.Id, second.Id);
            options = await s.Missions.EvaluateRerouteAsync(mission, s.Inside.Id);
            AssertTrue(options.AlternativeEligible, "another captain of the set");
            AssertEqual(second.Name, options.AlternativeCaptainName);
        }

        private static async Task RequeueAsync(Scene s)
        {
            Captain second = await s.CaptainAsync("second-inside", CaptainTierEnum.Standard);
            Mission mission = await s.MissionAsync("requeued", s.Inside.Id, second.Id);

            // What recovery leaves after a process exit: the stage is Pending again, with no captain, and its captain is busy.
            mission.CaptainId = null;
            mission.Status = MissionStatusEnum.Pending;
            mission.RedispatchAttempts = 1;
            mission = await s.Fx.Db.Missions.UpdateAsync(mission);
            s.Inside.State = CaptainStateEnum.Stopping;
            await s.Fx.Db.Captains.UpdateAsync(s.Inside);
            AssertEqual(second.Id, (await s.SelectAsync(mission)).Selected?.Id, "the other captain of the set");

            second.State = CaptainStateEnum.Stopping;
            await s.Fx.Db.Captains.UpdateAsync(second);
            AssertNull((await s.SelectAsync(mission)).Selected, "and then nobody, though a captain outside the set is idle");
        }

        private static async Task RescueAsync(Scene s)
        {
            Mission failed = await s.MissionAsync("checked", s.Inside.Id);
            failed.Status = MissionStatusEnum.Failed;
            failed.FailureKind = MissionFailureKindEnum.Compile;
            failed.FailureReason = "Definition-of-Done gate failed (Compile): build phase exited 1";
            failed.DiffSnapshot = "diff --git a/x.cs b/x.cs\n+++ b/x.cs\n+broken";
            failed.LastUpdateUtc = DateTime.UtcNow;
            failed = await s.Fx.Db.Missions.UpdateAsync(failed);

            MissionRecoveryCoordinator coordinator = new MissionRecoveryCoordinator(Quiet(), s.Fx.Db, new ArmadaSettings { MaxMissionRecoveryAttempts = 2 });
            await coordinator.MaintainAsync();
            Mission rescue = (await s.Fx.Db.Missions.EnumerateByVesselAsync(s.Fx.Vessel1.Id)).Single(m => m.IsRescue && m.RescueOfMissionId == failed.Id);
            AssertEqual(failed.AllowedCaptainSetId, rescue.AllowedCaptainSetId, "the rescue keeps the set");
            AssertEqual(failed.RequestedByEmployeeId, rescue.RequestedByEmployeeId, "and who asked for the work");
            AssertEqual(s.Inside.Id, (await s.SelectAsync(rescue)).Selected?.Id, "it is routed inside the set");
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Scene, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                Scene scene = await Scene.CreateAsync(fx).ConfigureAwait(false);
                await body(scene).ConfigureAwait(false);
            }, tags: new List<string> { TestTags.Negative, TestTags.Database });
        }

        // An employee's work that may use Inside only, beside Outside: idle, stronger, and of the same tenant and owner.
        private sealed class Scene
        {
            internal AuthorityFixture Fx { get; }

            internal MissionService Missions { get; }

            internal Captain Inside { get; private set; } = null!;

            internal Captain Outside { get; private set; } = null!;

            private Scene(AuthorityFixture fx)
            {
                Fx = fx;
                LoggingModule logging = Quiet();
                ArmadaSettings settings = new ArmadaSettings();
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, fx.Db, settings, git);
                Missions = new MissionService(logging, fx.Db, settings, docks, new CaptainService(logging, fx.Db, settings, git, docks));
            }

            internal static async Task<Scene> CreateAsync(AuthorityFixture fx)
            {
                Scene scene = new Scene(fx);
                scene.Outside = await scene.CaptainAsync("outside", CaptainTierEnum.Premium).ConfigureAwait(false);
                scene.Inside = await scene.CaptainAsync("inside", CaptainTierEnum.Standard).ConfigureAwait(false);
                return scene;
            }

            internal async Task<Captain> CaptainAsync(string name, CaptainTierEnum tier)
            {
                Captain captain = await Fx.Employees.CaptainAsync(name).ConfigureAwait(false);
                captain.Tier = tier;
                return await Fx.Db.Captains.UpdateAsync(captain).ConfigureAwait(false);
            }

            // A mission of the VP's run, limited to the given captains, or a person's mission without a set.
            internal async Task<Mission> MissionAsync(string title, params string[]? allowed)
            {
                Mission mission = new Mission(title, "do it") { TenantId = EmployeeFixture.TenantA, UserId = Fx.Admin.UserId, VesselId = Fx.Vessel1.Id };
                if (allowed != null && allowed.Length > 0 && allowed[0] != null)
                {
                    new DispatchTerms
                    {
                        RequestedByEmployeeId = Fx.Vp.Id,
                        AllowedCaptainSetId = await Fx.Db.DispatchTerms.CreateSetAsync(EmployeeFixture.TenantA, allowed).ConfigureAwait(false)
                    }.ApplyTo(mission);
                }

                return await Fx.Db.Missions.CreateAsync(mission).ConfigureAwait(false);
            }

            internal Task<CaptainAdmissionSelection> SelectAsync(Mission mission)
            {
                return Missions.Context.MissionAdmissionPipeline.SelectCaptainAdmissionAsync(mission, CancellationToken.None);
            }
        }
    }
}
