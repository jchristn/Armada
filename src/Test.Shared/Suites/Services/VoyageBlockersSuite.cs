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
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Why isn't this voyage finished? (R17-6.1 to R17-6.6): one scenario per blocker reason, three blockers ordered by
    /// which holds the voyage longest, none for a finished voyage, and the restart that clears a stage held over budget.
    /// </summary>
    public sealed class VoyageBlockersSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.VoyageBlockers";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("waiting_for_capacity", "A Pending stage whose only captain is busy waits for capacity, since its open wait started", TestTags.Positive, async h =>
            {
                Captain busy = await AddCaptainAsync(h, "busy", CaptainStateEnum.Working).ConfigureAwait(false);
                Mission running = await AddMissionAsync(h, "Running", MissionStatusEnum.InProgress, m => m.CaptainId = busy.Id).ConfigureAwait(false);
                busy.ActiveMissionCount = 1;
                busy.ActiveMissionIds = new List<string> { running.Id };
                await h.Db.Captains.UpdateAsync(busy).ConfigureAwait(false);
                Mission waiting = await AddMissionAsync(h, "Waiting", MissionStatusEnum.Pending).ConfigureAwait(false);
                DateTime started = DateTime.UtcNow.AddMinutes(-7);
                await h.Db.MissionWaitIntervals.CreateAsync(new MissionWaitInterval { MissionId = waiting.Id, VoyageId = h.Voyage.Id, Gate = MissionWaitGateEnum.CaptainSlot, StartedUtc = started }).ConfigureAwait(false);
                VoyageBlocker blocker = Only(await ExplainAsync(h).ConfigureAwait(false), waiting.Id);
                AssertEqual(VoyageBlockerReasonEnum.WaitingForCapacity, blocker.Reason, "reason (" + blocker.DetailCode + ": " + blocker.Summary + ")");
                AssertNotNull(blocker.DetailCode, "the assignment blocker reason is kept");
                AssertTrue(Math.Abs((blocker.SinceUtc - started).TotalSeconds) < 2, "since the open wait started");
                AssertContains("Stage \"Waiting\"", blocker.Summary);
                AssertEqual(VoyageBlockerActionEnum.ChooseCaptain, blocker.Actions.Single().Kind);
            }));

            cases.Add(Case("vessel_voyage_limit_offers_the_setting", "A stage held by the vessel's voyage limit offers the vessel's parallel voyages first, then a captain", TestTags.Positive, h =>
            {
                Mission waiting = new Mission { Title = "Waiting", VesselId = "vsl_limit", Status = MissionStatusEnum.Pending };
                List<VoyageBlockerAction> actions = VoyageBlockerRules.ActionsFor(VoyageBlockerReasonEnum.WaitingForCapacity, waiting, nameof(MissionAssignmentBlockerReasonEnum.VesselVoyageLimit));
                AssertEqual("EditVessel,ChooseCaptain", String.Join(",", actions.Select(a => a.Kind)));
                AssertEqual("PUT", actions[0].Method);
                AssertEqual("/api/v1/vessels/vsl_limit", actions[0].Path);
                AssertContains("MaxParallelVoyages", actions[0].Summary);
                List<VoyageBlockerAction> other = VoyageBlockerRules.ActionsFor(VoyageBlockerReasonEnum.WaitingForCapacity, waiting, nameof(MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit));
                AssertEqual("ChooseCaptain", String.Join(",", other.Select(a => a.Kind)), "another capacity reason keeps only Choose captain");
                return Task.CompletedTask;
            }));

            cases.Add(Case("no_eligible_captain", "A Pending stage with no captain at all has no eligible captain", TestTags.Negative, async h =>
            {
                Mission waiting = await AddMissionAsync(h, "Orphan", MissionStatusEnum.Pending).ConfigureAwait(false);
                VoyageBlocker blocker = Only(await ExplainAsync(h).ConfigureAwait(false), waiting.Id);
                AssertEqual(VoyageBlockerReasonEnum.NoEligibleCaptain, blocker.Reason, blocker.DetailCode + ": " + blocker.Summary);
                AssertContains("has no captain that can take it", blocker.Summary);
            }));

            cases.Add(Case("waiting_on_dependency", "A stage behind an unfinished earlier stage names it, and is listed after the stage holding it", TestTags.Positive, async h =>
            {
                await AddCaptainAsync(h, "idle", CaptainStateEnum.Idle).ConfigureAwait(false);
                Mission first = await AddMissionAsync(h, "Implement", MissionStatusEnum.Review, m => { m.RequiresReview = true; m.ReviewRequestedUtc = DateTime.UtcNow.AddMinutes(-1); }).ConfigureAwait(false);
                Mission second = await AddMissionAsync(h, "Test", MissionStatusEnum.Pending, m => m.DependsOnMissionId = first.Id).ConfigureAwait(false);
                VoyageBlockerReport report = await ExplainAsync(h).ConfigureAwait(false);
                VoyageBlocker blocker = Only(report, second.Id);
                AssertEqual(VoyageBlockerReasonEnum.WaitingOnDependency, blocker.Reason, blocker.DetailCode + ": " + blocker.Summary);
                AssertEqual("Stage \"Test\" is waiting for stage \"Implement\" to finish.", blocker.Summary);
                AssertEqual(first.Id, report.Blockers[0].MissionId, "the stage holding the voyage comes first even though the dependent waited longer");
                AssertEqual(0, blocker.Actions.Count, "a dependency clears by itself");
            }));

            cases.Add(Case("held_for_review", "A stage in Review waits for a person, since the review was requested, until its deadline, with Release hold", TestTags.Positive, async h =>
            {
                DateTime requested = DateTime.UtcNow.AddMinutes(-12);
                DateTime deadline = DateTime.UtcNow.AddHours(2);
                Mission review = await AddMissionAsync(h, "Review me", MissionStatusEnum.Review, m => { m.RequiresReview = true; m.ReviewRequestedUtc = requested; m.ReviewDeadlineUtc = deadline; }).ConfigureAwait(false);
                VoyageBlocker blocker = Only(await ExplainAsync(h).ConfigureAwait(false), review.Id);
                AssertEqual(VoyageBlockerReasonEnum.HeldForReview, blocker.Reason);
                AssertTrue(Math.Abs((blocker.SinceUtc - requested).TotalSeconds) < 2, "since the request");
                AssertTrue(Math.Abs((blocker.EstimatedClearUtc!.Value - deadline).TotalSeconds) < 2, "the deadline is the estimate");
                VoyageBlockerAction action = blocker.Actions.Single();
                AssertEqual(VoyageBlockerActionEnum.ReleaseHold, action.Kind);
                AssertEqual("/api/v1/missions/" + review.Id + "/review/approve", action.Path);
            }));

            cases.Add(Case("awaiting_and_in_progress_landing", "Produced work in the merge queue awaits landing while Queued and is landing while Testing", TestTags.Positive, async h =>
            {
                Mission queued = await AddMissionAsync(h, "Queued work", MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                Mission testing = await AddMissionAsync(h, "Testing work", MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                Mission unqueued = await AddMissionAsync(h, "Unqueued work", MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                await h.Db.MergeEntries.CreateAsync(new MergeEntry("armada/q") { MissionId = queued.Id, Status = MergeStatusEnum.Queued, CreatedUtc = DateTime.UtcNow.AddMinutes(-3) }).ConfigureAwait(false);
                await h.Db.MergeEntries.CreateAsync(new MergeEntry("armada/t") { MissionId = testing.Id, Status = MergeStatusEnum.Testing, TestStartedUtc = DateTime.UtcNow.AddMinutes(-1) }).ConfigureAwait(false);
                VoyageBlockerReport report = await ExplainAsync(h).ConfigureAwait(false);
                AssertEqual(VoyageBlockerReasonEnum.AwaitingLanding, Only(report, queued.Id).Reason);
                AssertEqual("Queued", Only(report, queued.Id).DetailCode);
                AssertEqual(VoyageBlockerReasonEnum.LandingInProgress, Only(report, testing.Id).Reason);
                AssertContains("merge queue is testing", Only(report, testing.Id).Summary);
                AssertEqual(VoyageBlockerReasonEnum.AwaitingLanding, Only(report, unqueued.Id).Reason, "produced work not yet queued");
            }));

            cases.Add(Case("landing_failed", "A LandingFailed stage offers Retry landing and Restart stage", TestTags.Negative, async h =>
            {
                Mission failed = await AddMissionAsync(h, "Conflicted", MissionStatusEnum.LandingFailed, m => m.FailureReason = "Merge conflict in src/a.cs.").ConfigureAwait(false);
                VoyageBlockerReport report = await ExplainAsync(h).ConfigureAwait(false);
                VoyageBlocker blocker = Only(report, failed.Id);
                AssertEqual(VoyageBlockerReasonEnum.LandingFailed, blocker.Reason);
                AssertEqual("Stage \"Conflicted\" could not land: Merge conflict in src/a.cs.", blocker.Summary);
                AssertEqual(ServerMessages.StageLandingFailedWhy, blocker.SummaryKey);
                AssertEqual(blocker.Summary, ServerMessage.Fill(blocker.SummaryKey!, blocker.SummaryParams!), "a client words it from the key and the values");
                AssertEqual(blocker.SummaryKey, report.SummaryKey);
                AssertEqual(VoyageBlockerActionEnum.RetryLanding, blocker.Actions[0].Kind);
                AssertEqual(VoyageBlockerActionEnum.RestartStage, blocker.Actions[1].Kind);
            }));

            cases.Add(Case("backing_off", "A Pending stage whose launch failed backs off until its next attempt", TestTags.Negative, async h =>
            {
                Captain captain = await AddCaptainAsync(h, "flaky", CaptainStateEnum.Idle).ConfigureAwait(false);
                h.Captains.OnLaunchAgent = (_, _, _) => throw new InvalidOperationException("the runtime binary is missing");
                Mission mission = await AddMissionAsync(h, "Launch me", MissionStatusEnum.Pending).ConfigureAwait(false);
                await h.Missions.TryAssignAsync(mission, h.Vessel).ConfigureAwait(false);
                mission = (await h.Db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Pending, mission.Status, "the failed launch returns the stage to Pending");
                VoyageBlocker blocker = Only(await ExplainAsync(h).ConfigureAwait(false), mission.Id);
                AssertEqual(VoyageBlockerReasonEnum.BackingOff, blocker.Reason, blocker.DetailCode + ": " + blocker.Summary);
                AssertNotNull(blocker.EstimatedClearUtc, "the next attempt is the estimate");
            }));

            cases.Add(Case("over_budget_held_and_running", "A stage held over budget offers Extend budget, Choose captain and Restart; one running past its budget is reported too", TestTags.Negative, async h =>
            {
                Captain worker = await AddCaptainAsync(h, "worker", CaptainStateEnum.Working).ConfigureAwait(false);
                Mission held = await AddMissionAsync(h, "Slow stage", MissionStatusEnum.Blocked, m =>
                {
                    m.FailureKind = MissionFailureKindEnum.MaxRuntimeExceeded;
                    m.StageBudgetMinutes = 20;
                    m.StageElapsedMs = 21 * 60000L;
                }).ConfigureAwait(false);
                Mission running = await AddMissionAsync(h, "Long stage", MissionStatusEnum.InProgress, m =>
                {
                    m.CaptainId = worker.Id;
                    m.StageBudgetMinutes = 1;
                    m.StageElapsedMs = 3 * 60000L;
                }).ConfigureAwait(false);
                VoyageBlockerReport report = await ExplainAsync(h).ConfigureAwait(false);
                VoyageBlocker heldBlocker = Only(report, held.Id);
                AssertEqual(VoyageBlockerReasonEnum.OverBudget, heldBlocker.Reason);
                AssertContains("of 20 min", heldBlocker.Summary);
                AssertEqual("ExtendBudget,ChooseCaptain,RestartStage", String.Join(",", heldBlocker.Actions.Select(a => a.Kind)));
                VoyageBlocker runningBlocker = Only(report, running.Id);
                AssertEqual(VoyageBlockerReasonEnum.OverBudget, runningBlocker.Reason);
                AssertContains("past its 1 min budget and still running", runningBlocker.Summary);
                AssertEqual(0, runningBlocker.Actions.Count, "a running stage has nothing to press");
                AssertEqual(0, report.RunningMissions, "an over-budget stage is not counted as simply running");
            }));

            cases.Add(Case("paused_for_person", "A Blocked or Failed stage needs a person: Blocked returns to Pending through PUT status, Failed restarts", TestTags.Negative, async h =>
            {
                Mission blocked = await AddMissionAsync(h, "Blocked stage", MissionStatusEnum.Blocked, m => { m.FailureKind = MissionFailureKindEnum.DependencyFailed; m.FailureReason = "Its Worker failed."; }).ConfigureAwait(false);
                Mission failed = await AddMissionAsync(h, "Failed stage", MissionStatusEnum.Failed, m => m.FailureReason = "Tests failed.").ConfigureAwait(false);
                VoyageBlockerReport report = await ExplainAsync(h).ConfigureAwait(false);
                VoyageBlocker b = Only(report, blocked.Id);
                AssertEqual(VoyageBlockerReasonEnum.PausedForPerson, b.Reason);
                AssertEqual("DependencyFailed", b.DetailCode);
                AssertEqual("PUT", b.Actions.Single().Method);
                AssertEqual("/api/v1/missions/" + blocked.Id + "/status", b.Actions.Single().Path);
                VoyageBlocker f = Only(report, failed.Id);
                AssertEqual(VoyageBlockerReasonEnum.PausedForPerson, f.Reason);
                AssertEqual("/api/v1/missions/" + failed.Id + "/restart", f.Actions.Single().Path);
            }));

            cases.Add(Case("recovery_pending", "A running stage whose captain stalled or disappeared waits for recovery", TestTags.Negative, async h =>
            {
                Captain stalled = await AddCaptainAsync(h, "stalled", CaptainStateEnum.Stalled).ConfigureAwait(false);
                Mission onStalled = await AddMissionAsync(h, "On stalled", MissionStatusEnum.InProgress, m => m.CaptainId = stalled.Id).ConfigureAwait(false);
                Captain gone = await AddCaptainAsync(h, "gone", CaptainStateEnum.Working).ConfigureAwait(false);
                Mission orphan = await AddMissionAsync(h, "Orphaned", MissionStatusEnum.Assigned, m => m.CaptainId = gone.Id).ConfigureAwait(false);
                await h.Db.Captains.DeleteAsync(gone.Id).ConfigureAwait(false);
                VoyageBlockerReport report = await ExplainAsync(h).ConfigureAwait(false);
                AssertEqual(VoyageBlockerReasonEnum.RecoveryPending, Only(report, onStalled.Id).Reason);
                AssertEqual("Stalled", Only(report, onStalled.Id).DetailCode);
                AssertEqual(VoyageBlockerReasonEnum.RecoveryPending, Only(report, orphan.Id).Reason);
                AssertEqual("CaptainMissing", Only(report, orphan.Id).DetailCode);
            }));

            cases.Add(Case("unknown_is_the_last_resort", "An open voyage whose stages all finished, or that has none, gets one Unknown blocker", TestTags.Negative, async h =>
            {
                VoyageBlockerReport empty = await ExplainAsync(h).ConfigureAwait(false);
                AssertEqual(VoyageBlockerReasonEnum.Unknown, empty.Blockers.Single().Reason);
                AssertContains("has no stages", empty.Summary);
                await AddMissionAsync(h, "Done", MissionStatusEnum.Complete).ConfigureAwait(false);
                VoyageBlockerReport settled = await ExplainAsync(h).ConfigureAwait(false);
                AssertEqual(VoyageBlockerReasonEnum.Unknown, settled.MainReason);
                AssertNull(settled.Blockers.Single().MissionId, "voyage-wide");
                AssertContains("closes on the next dispatch pass", settled.Summary);
            }));

            cases.Add(Case("running_stage_is_not_a_blocker", "A stage simply running is counted, not listed", TestTags.Positive, async h =>
            {
                Captain worker = await AddCaptainAsync(h, "worker", CaptainStateEnum.Working).ConfigureAwait(false);
                await AddMissionAsync(h, "Running", MissionStatusEnum.InProgress, m => m.CaptainId = worker.Id).ConfigureAwait(false);
                VoyageBlockerReport report = await ExplainAsync(h).ConfigureAwait(false);
                AssertEqual(0, report.BlockerCount);
                AssertNull(report.MainReason);
                AssertEqual(1, report.RunningMissions);
                AssertEqual("Nothing blocks the voyage: 1 stage is running.", report.Summary);
            }));

            cases.Add(Case("three_blockers_longest_first", "A voyage with three different blockers lists all three, the one holding it longest first", TestTags.Positive, async h =>
            {
                Captain busy = await AddCaptainAsync(h, "busy", CaptainStateEnum.Working).ConfigureAwait(false);
                Mission running = await AddMissionAsync(h, "Running", MissionStatusEnum.InProgress, m => m.CaptainId = busy.Id).ConfigureAwait(false);
                busy.ActiveMissionCount = 1;
                busy.ActiveMissionIds = new List<string> { running.Id };
                await h.Db.Captains.UpdateAsync(busy).ConfigureAwait(false);
                Mission review = await AddMissionAsync(h, "Review", MissionStatusEnum.Review, m => { m.RequiresReview = true; m.ReviewRequestedUtc = DateTime.UtcNow.AddMinutes(-10); }).ConfigureAwait(false);
                Mission landing = await AddMissionAsync(h, "Landing", MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                await h.Db.MergeEntries.CreateAsync(new MergeEntry("armada/l") { MissionId = landing.Id, Status = MergeStatusEnum.Queued, CreatedUtc = DateTime.UtcNow.AddMinutes(-60) }).ConfigureAwait(false);
                Mission capacity = await AddMissionAsync(h, "Capacity", MissionStatusEnum.Pending).ConfigureAwait(false);
                await h.Db.MissionWaitIntervals.CreateAsync(new MissionWaitInterval { MissionId = capacity.Id, VoyageId = h.Voyage.Id, Gate = MissionWaitGateEnum.CaptainSlot, StartedUtc = DateTime.UtcNow.AddMinutes(-30) }).ConfigureAwait(false);
                VoyageBlockerReport report = await ExplainAsync(h).ConfigureAwait(false);
                AssertEqual(3, report.BlockerCount, String.Join("; ", report.Blockers.Select(b => b.Reason + " " + b.MissionTitle)));
                AssertEqual("Landing,Capacity,Review", String.Join(",", report.Blockers.Select(b => b.MissionTitle)));
                AssertEqual(VoyageBlockerReasonEnum.AwaitingLanding, report.MainReason);
                AssertEqual(report.Blockers[0].Summary, report.Summary);
                AssertEqual(1, report.RunningMissions);
            }));

            cases.Add(Case("finished_voyage_has_none", "A Complete, Failed or Cancelled voyage has no blockers even with unfinished stages", TestTags.Positive, async h =>
            {
                await AddMissionAsync(h, "Leftover", MissionStatusEnum.Pending).ConfigureAwait(false);
                foreach (VoyageStatusEnum status in new[] { VoyageStatusEnum.Complete, VoyageStatusEnum.Failed, VoyageStatusEnum.Cancelled })
                {
                    h.Voyage.Status = status;
                    await h.Db.Voyages.UpdateAsync(h.Voyage).ConfigureAwait(false);
                    VoyageBlockerReport report = await ExplainAsync(h).ConfigureAwait(false);
                    AssertTrue(report.Finished, status + " is finished");
                    AssertEqual(0, report.Blockers.Count, status + " has no blockers");
                    AssertNull(report.MainReason);
                }
            }));

            cases.Add(Case("rules_cover_every_assignment_reason", "Every assignment blocker reason maps to a voyage reason, and every merge status too", TestTags.Positive, h =>
            {
                foreach (MissionAssignmentBlockerReasonEnum reason in Enum.GetValues<MissionAssignmentBlockerReasonEnum>())
                    AssertTrue(VoyageBlockerRules.ForAssignment(reason) != VoyageBlockerReasonEnum.Unknown, reason + " maps to a known reason");
                AssertEqual(VoyageBlockerReasonEnum.Frozen, VoyageBlockerRules.ForAssignment(MissionAssignmentBlockerReasonEnum.Frozen));
                AssertEqual(VoyageBlockerReasonEnum.BackingOff, VoyageBlockerRules.ForAssignment(MissionAssignmentBlockerReasonEnum.LaunchFailing));
                AssertEqual(VoyageBlockerReasonEnum.WaitingOnDependency, VoyageBlockerRules.ForAssignment(MissionAssignmentBlockerReasonEnum.ParentNotFinished));
                AssertEqual(VoyageBlockerReasonEnum.LandingInProgress, VoyageBlockerRules.ForMergeEntry(MergeStatusEnum.Passed));
                AssertEqual(VoyageBlockerReasonEnum.LandingFailed, VoyageBlockerRules.ForMergeEntry(MergeStatusEnum.Failed));
                return Task.CompletedTask;
            }));

            cases.Add(Case("change_fingerprint", "The change fingerprint follows the set of blockers, not times or running counts", TestTags.Positive, h =>
            {
                VoyageBlockerReport a = new VoyageBlockerReport { VoyageId = "vyg_1", RunningMissions = 1 };
                a.Blockers.Add(new VoyageBlocker { Reason = VoyageBlockerReasonEnum.HeldForReview, MissionId = "msn_1", SinceUtc = DateTime.UtcNow });
                VoyageBlockerReport b = new VoyageBlockerReport { VoyageId = "vyg_1", RunningMissions = 3 };
                b.Blockers.Add(new VoyageBlocker { Reason = VoyageBlockerReasonEnum.HeldForReview, MissionId = "msn_1", SinceUtc = DateTime.UtcNow.AddHours(-1) });
                AssertEqual(VoyageBlockersChange.Fingerprint(a), VoyageBlockersChange.Fingerprint(b));
                b.Blockers[0].Reason = VoyageBlockerReasonEnum.LandingFailed;
                AssertFalse(VoyageBlockersChange.Fingerprint(a) == VoyageBlockersChange.Fingerprint(b), "a changed reason is a change");
                a.MainReason = VoyageBlockerReasonEnum.HeldForReview;
                a.BlockerCount = 1;
                VoyageBlockersChange change = VoyageBlockersChange.From(a);
                AssertEqual("msn_1", change.MainMissionId);
                AssertEqual(1, change.BlockerCount);
                return Task.CompletedTask;
            }));

            cases.Add(Case("restart_held_stage_with_budget_and_captain", "A stage held over budget restarts on its branch with a longer budget, or on a chosen captain, and its reroute exclusions clear", TestTags.Positive, async h =>
            {
                Captain chosen = await AddCaptainAsync(h, "chosen", CaptainStateEnum.Idle).ConfigureAwait(false);
                Mission held = await AddMissionAsync(h, "Held", MissionStatusEnum.Blocked, m =>
                {
                    m.FailureKind = MissionFailureKindEnum.MaxRuntimeExceeded;
                    m.FailureReason = "Over budget";
                    m.StageBudgetMinutes = 10;
                    m.StageElapsedMs = 11 * 60000L;
                    m.StageReroutes = 2;
                    m.BranchName = "armada/held-work";
                }).ConfigureAwait(false);
                AssertTrue(MissionRestartRules.CanRestart(held), "a held stage can restart");
                await AssertThrowsAsync<ArgumentException>(() => MissionRestartRules.ApplyAsync(h.Db, held, 11, null)).ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentOutOfRangeException>(() => MissionRestartRules.ApplyAsync(h.Db, held, 2000, null)).ConfigureAwait(false);
                await AssertThrowsAsync<ArgumentException>(() => MissionRestartRules.ApplyAsync(h.Db, held, null, "cpt_missing")).ConfigureAwait(false);
                await MissionRestartRules.ApplyAsync(h.Db, held, 30, chosen.Id).ConfigureAwait(false);
                AssertEqual(30, held.StageBudgetMinutes);
                AssertEqual(chosen.Id, held.RequestedCaptainId);
                AssertTrue(held.CaptainTarget!.Strict, "a strict pin");
                AssertEqual(0, held.StageReroutes, "exclusions clear");
                Mission restarted = await h.Missions.RestartAsync(held).ConfigureAwait(false);
                Mission stored = (await h.Db.Missions.ReadAsync(restarted.Id).ConfigureAwait(false))!;
                AssertTrue(stored.Status != MissionStatusEnum.Blocked, "no longer held: " + stored.Status);
                AssertEqual("armada/held-work", stored.BranchName, "it continues on its branch");
                AssertEqual(30, stored.StageBudgetMinutes, "the new budget is stored");
                AssertNull(stored.FailureKind, "the hold clears");

                Mission other = await AddMissionAsync(h, "Blocked otherwise", MissionStatusEnum.Blocked, m => m.FailureKind = MissionFailureKindEnum.DependencyFailed).ConfigureAwait(false);
                AssertFalse(MissionRestartRules.CanRestart(other), "only a stage held over budget restarts from Blocked");
                await AssertThrowsAsync<InvalidOperationException>(() => h.Missions.RestartAsync(other)).ConfigureAwait(false);
            }));

            return new TestSuiteDescriptor(SuiteId, "Why isn't this voyage finished (R17-6.1 to R17-6.6)", cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Harness, Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName,
                executeAsync: async (CancellationToken ct) =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    Harness h = await BuildAsync(testDb.Driver).ConfigureAwait(false);
                    await body(h).ConfigureAwait(false);
                },
                tags: new List<string> { tag });
        }

        private static async Task AssertThrowsAsync<T>(Func<Task> action) where T : Exception
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (T)
            {
                return;
            }
            throw new AssertionException("expected " + typeof(T).Name);
        }

        private static Task<VoyageBlockerReport> ExplainAsync(Harness h)
        {
            return new VoyageBlockerExplainer(h.Db, h.Missions).ExplainAsync(h.Voyage);
        }

        private static VoyageBlocker Only(VoyageBlockerReport report, string missionId)
        {
            List<VoyageBlocker> matches = report.Blockers.Where(b => b.MissionId == missionId).ToList();
            if (matches.Count != 1)
                throw new AssertionException("expected one blocker for " + missionId + ", found " + matches.Count + ": " + String.Join("; ", report.Blockers.Select(b => b.Reason + " " + b.MissionId)));
            return matches[0];
        }

        private static async Task<Harness> BuildAsync(DatabaseDriver db)
        {
            LoggingModule logging = LocalLogging.Create();
            ArmadaSettings settings = new ArmadaSettings();
            settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_blockers_docks_" + Guid.NewGuid().ToString("N"));
            settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_blockers_repos_" + Guid.NewGuid().ToString("N"));
            DirCreatingGitService git = new DirCreatingGitService();
            IDockService docks = new DockService(logging, db, settings, git);
            CaptainService captains = new CaptainService(logging, db, settings, git, docks);
            MissionService missions = new MissionService(logging, db, settings, docks, captains, git: git);
            int nextPid = 7000;
            captains.OnLaunchAgent = (_, _, _) => Task.FromResult(++nextPid);
            missions.OnGetMissionOutput = _ => "output";
            Vessel vessel = new Vessel("blockers-vessel", "https://github.com/test/repo.git");
            vessel.LocalPath = Path.Combine(Path.GetTempPath(), "armada_blockers_bare_" + Guid.NewGuid().ToString("N"));
            vessel.WorkingDirectory = Path.Combine(Path.GetTempPath(), "armada_blockers_work_" + Guid.NewGuid().ToString("N"));
            vessel.DefaultBranch = "main";
            vessel = await db.Vessels.CreateAsync(vessel).ConfigureAwait(false);
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("blockers") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
            return new Harness { Db = db, Missions = missions, Captains = captains, Vessel = vessel, Voyage = voyage };
        }

        private static async Task<Captain> AddCaptainAsync(Harness h, string name, CaptainStateEnum state)
        {
            return await h.Db.Captains.CreateAsync(new Captain(name) { State = state, Model = "model-" + name }).ConfigureAwait(false);
        }

        private static async Task<Mission> AddMissionAsync(Harness h, string title, MissionStatusEnum status, Action<Mission>? configure = null)
        {
            Mission mission = new Mission(title, "explain me");
            mission.VesselId = h.Vessel.Id;
            mission.VoyageId = h.Voyage.Id;
            mission.EmployeeName = "Worker";
            mission.Status = status;
            configure?.Invoke(mission);
            return await h.Db.Missions.CreateAsync(mission).ConfigureAwait(false);
        }

        #endregion

        #region Private-Types

        private sealed class Harness
        {
            public DatabaseDriver Db { get; set; } = null!;

            public MissionService Missions { get; set; } = null!;

            public CaptainService Captains { get; set; } = null!;

            public Vessel Vessel { get; set; } = null!;

            public Voyage Voyage { get; set; } = null!;
        }

        #endregion
    }
}
