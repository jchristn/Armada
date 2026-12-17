namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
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
    /// R17-2.8: regression tests for the bugs that lived in the gaps between recovery owners (the lost landing in every
    /// publishing mode is <c>Services.LostLandingRecovery</c>). A graded battery task's held stages are released and the
    /// recovery owner does not bring them back; and scratch a review stage leaves in its dock is removed by a real-git
    /// landing through <c>MissionLandingHandler</c>, while a work stage's untracked files are never deleted.
    /// </summary>
    public sealed class RecoveryGapRegressionSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.RecoveryGapRegression";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("battery_release_frees_the_held_slot", "A graded battery voyage's Review Judge and WorkProduced stages are cancelled so the pack's next task can start, and lost-landing recovery leaves them cancelled", async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                ArmadaSettings settings = new ArmadaSettings();
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, db, settings, git);
                CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                AdmiralService admiral = new AdmiralService(logging, db, settings, captains, new MissionService(logging, db, settings, docks, captains), new VoyageService(logging, db), docks);
                AdmiralBatteryTaskDispatcher dispatcher = new AdmiralBatteryTaskDispatcher(admiral, db, logging);

                Vessel vessel = await db.Vessels.CreateAsync(new Vessel("battery-fixture", "https://example.invalid/fixture.git"), ct).ConfigureAwait(false);
                Voyage voyage = await db.Voyages.CreateAsync(new Voyage(AdmiralBatteryTaskDispatcher.VoyageTitlePrefix + "fix-bug") { IsEvaluation = true, Status = VoyageStatusEnum.InProgress }, ct).ConfigureAwait(false);
                DateTime old = DateTime.UtcNow.AddMinutes(-30);
                Mission worker = await db.Missions.CreateAsync(new Mission("worker") { VoyageId = voyage.Id, VesselId = vessel.Id, EmployeeName = LegacyPersonaDuties.Worker, Status = MissionStatusEnum.WorkProduced, BranchName = "armada/w", LastUpdateUtc = old }, ct).ConfigureAwait(false);
                Mission tester = await db.Missions.CreateAsync(new Mission("tester") { VoyageId = voyage.Id, VesselId = vessel.Id, EmployeeName = LegacyPersonaDuties.TestEngineer, Status = MissionStatusEnum.WorkProduced, DependsOnMissionId = worker.Id, BranchName = "armada/t", LastUpdateUtc = old }, ct).ConfigureAwait(false);
                Mission judge = await db.Missions.CreateAsync(new Mission("judge") { VoyageId = voyage.Id, VesselId = vessel.Id, EmployeeName = LegacyPersonaDuties.Judge, Status = MissionStatusEnum.Review, DependsOnMissionId = tester.Id, RequiresReview = true, LastUpdateUtc = old }, ct).ConfigureAwait(false);
                foreach (Mission held in new[] { worker, tester, judge })
                    AssertTrue(VoyageSlotPolicy.HoldsVoyage(held.Status), held.Title + " holds the voyage slot before release");

                int released = await dispatcher.ReleaseAsync(voyage.Id, ct).ConfigureAwait(false);
                AssertEqual(3, released, "every stage still holding the slot is released");

                await admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), ct).ConfigureAwait(false);
                foreach (Mission held in new[] { worker, tester, judge })
                {
                    Mission after = (await db.Missions.ReadAsync(held.Id, ct).ConfigureAwait(false))!;
                    AssertEqual(MissionStatusEnum.Cancelled, after.Status, held.Title + " stays released");
                    AssertFalse(VoyageSlotPolicy.HoldsVoyage(after.Status), held.Title + " no longer holds the slot");
                    AssertEqual(0, after.AdmiralRestartRecoveries, held.Title + ": the recovery owner spent nothing on it");
                }
            }));

            foreach (bool reviewStage in new[] { true, false })
            {
                bool review = reviewStage;
                cases.Add(CaseAsync(review ? "review_scratch_removed_end_to_end" : "work_stage_untracked_files_kept",
                    review
                        ? "A Judge's untracked scratch in its dock is removed by a real MergeAndPush landing, which completes and records mission.review_scratch_removed"
                        : "A Worker's untracked files are never removed by landing (negative control)", async ct =>
                {
                    using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: ct).ConfigureAwait(false);
                    Mission mission = s.Missions[0];
                    mission.EmployeeName = review ? LegacyPersonaDuties.Judge : LegacyPersonaDuties.Worker;
                    await s.Database.Missions.UpdateAsync(mission, ct).ConfigureAwait(false);
                    string scratch = Path.Combine(s.Docks[0].WorktreePath!, "judge-scratch.db");
                    await File.WriteAllTextAsync(scratch, "store file a review left behind", ct).ConfigureAwait(false);

                    Mission current = (await s.Database.Missions.ReadAsync(mission.Id, ct).ConfigureAwait(false))!;
                    await s.Landing.HandleMissionCompleteAsync(current, s.Docks[0]).ConfigureAwait(false);

                    Mission after = (await s.Database.Missions.ReadAsync(mission.Id, ct).ConfigureAwait(false))!;
                    bool scratchEvent = (await s.Database.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false))
                        .Any(e => e.EventType == "mission.review_scratch_removed");
                    if (review)
                    {
                        AssertEqual(MissionStatusEnum.Complete, after.Status, "the review lands: " + after.FailureReason);
                        AssertFalse(File.Exists(scratch), "the scratch file is removed");
                        AssertTrue(scratchEvent, "mission.review_scratch_removed is recorded");
                    }
                    else
                    {
                        AssertTrue(File.Exists(scratch), "a work stage's untracked file is kept");
                        AssertFalse(scratchEvent, "no scratch removal for a work stage");
                        AssertTrue(after.Status != MissionStatusEnum.Complete, "landing refuses a dirty work dock");
                    }
                }));
            }

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Recovery gap regressions", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: body,
                tags: new List<string> { TestTags.Reliability });
        }

        #endregion
    }
}
