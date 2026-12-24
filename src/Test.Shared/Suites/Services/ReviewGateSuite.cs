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
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Microsoft.Data.Sqlite;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for stage-level manual review gates in pipeline dispatch. Covers a reviewed stage
    /// entering Review and blocking downstream work, approving a review to complete the stage and
    /// release the next, denying a review to retry the same stage with feedback, denying a review to
    /// fail the pipeline and cancel downstream stages, and a single-stage reviewed worker that retains
    /// its dock until approval and then lands.
    /// </summary>
    public sealed class ReviewGateSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.ReviewGate";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Review Gate suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("approve_all_skips_human_gate", "Approve all skips reviewed stages without changing their pipeline template", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                ReviewScenario scenario = await CreateScenarioAsync(testDb.Driver, true, approvalOptions: new RunApprovalOptions { ApproveAll = true }).ConfigureAwait(false);
                long wakesBefore = scenario.Admiral.DispatchWakeRequests;
                await scenario.Missions.HandleCompletionAsync(scenario.WorkerCaptain, scenario.WorkerMission.Id).ConfigureAwait(false);
                AssertTrue(scenario.Admiral.DispatchWakeRequests > wakesBefore, "completion wakes the dispatcher");
                await scenario.Admiral.DispatchOnceAsync().ConfigureAwait(false);
                Mission reviewed = (await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.WorkProduced, reviewed.Status);
                AssertFalse(reviewed.RequiresReview);
                Mission downstream = (await testDb.Driver.Missions.ReadAsync(scenario.DownstreamMission!.Id).ConfigureAwait(false))!;
                AssertNotNull(downstream.CaptainId, "The next automated stage must still run.");
                Voyage persisted = (await testDb.Driver.Voyages.ReadAsync(scenario.Voyage.Id).ConfigureAwait(false))!;
                AssertTrue(persisted.ApprovalOptions!.ApproveAll);
            }));

            cases.Add(CaseAsync("review_timeout_applies_configured_default", "Review deadlines apply Approve or Deny and settle downstream stages", TestTags.Positive, async () =>
            {
                foreach (ApprovalTimeoutDecisionEnum decision in new[] { ApprovalTimeoutDecisionEnum.Approve, ApprovalTimeoutDecisionEnum.Deny })
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                    ReviewScenario scenario = await CreateScenarioAsync(testDb.Driver, true, approvalOptions: new RunApprovalOptions { TimeoutSeconds = 30, TimeoutDecision = decision }).ConfigureAwait(false);
                    await scenario.Missions.HandleCompletionAsync(scenario.WorkerCaptain, scenario.WorkerMission.Id).ConfigureAwait(false);
                    Mission pending = (await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false))!;
                    AssertEqual(MissionStatusEnum.Review, pending.Status);
                    AssertTrue(Math.Abs((pending.ReviewDeadlineUtc!.Value - pending.ReviewRequestedUtc!.Value).TotalSeconds - 30) < 2, "Review uses the run countdown.");
                    pending.ReviewDeadlineUtc = DateTime.UtcNow.AddSeconds(-1);
                    await testDb.Driver.Missions.UpdateAsync(pending).ConfigureAwait(false);
                    await scenario.Admiral.Recovery.RecoverOverdueReviewsAsync(CancellationToken.None).ConfigureAwait(false);
                    Mission resolved = (await testDb.Driver.Missions.ReadAsync(pending.Id).ConfigureAwait(false))!;
                    AssertEqual(decision == ApprovalTimeoutDecisionEnum.Approve ? MissionStatusEnum.Complete : MissionStatusEnum.Failed, resolved.Status);
                    AssertContains("Approval timer expired", resolved.ReviewComment!);
                    AssertNull(resolved.ReviewedByUserId);
                }
            }));

            cases.Add(CaseAsync("overdue_review_and_dangling_handoff_are_counted", "A review nobody answered frees its captain and a handoff nobody finished is driven again, and both are counted", TestTags.Reliability, async () =>
            {
                using MeasurementLog measured = new MeasurementLog("armada.reviews.overdue", "armada.handoffs.redriven");
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                ReviewScenario scenario = await CreateScenarioAsync(testDb.Driver, true, approvalOptions: new RunApprovalOptions { TimeoutSeconds = 30 }).ConfigureAwait(false);
                await scenario.Missions.HandleCompletionAsync(scenario.WorkerCaptain, scenario.WorkerMission.Id).ConfigureAwait(false);
                Mission held = (await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false))!;
                held.RequiresReview = false;
                held.ReviewDeadlineUtc = DateTime.UtcNow.AddSeconds(-1);
                await testDb.Driver.Missions.UpdateAsync(held).ConfigureAwait(false);
                await scenario.Admiral.Recovery.RecoverOverdueReviewsAsync(CancellationToken.None).ConfigureAwait(false);
                AssertTrue(measured.Sum("armada.reviews.overdue") >= 1, "the overdue review is counted");

                held = (await testDb.Driver.Missions.ReadAsync(held.Id).ConfigureAwait(false))!;
                held.Status = MissionStatusEnum.WorkProduced;
                await testDb.Driver.Missions.UpdateAsync(held).ConfigureAwait(false);
                await scenario.Admiral.HealthCheckAsync().ConfigureAwait(false);
                AssertTrue(measured.Sum("armada.handoffs.redriven") >= 1, "the handoff is counted");
            }));

            cases.Add(CaseAsync("reviewed_stage_enters_review_and_blocks_downstream_dispatch", "Reviewed stage enters Review and blocks downstream dispatch", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    ReviewScenario scenario = await CreateScenarioAsync(testDb.Driver, includeDownstreamStage: true).ConfigureAwait(false);

                    await scenario.Missions.HandleCompletionAsync(scenario.WorkerCaptain, scenario.WorkerMission.Id).ConfigureAwait(false);

                    Mission? reviewed = await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false);
                    Mission? downstream = await testDb.Driver.Missions.ReadAsync(scenario.DownstreamMission!.Id).ConfigureAwait(false);
                    Captain? workerCaptain = await testDb.Driver.Captains.ReadAsync(scenario.WorkerCaptain.Id).ConfigureAwait(false);
                    List<Dock> docks = await testDb.Driver.Docks.EnumerateByVesselAsync(scenario.Vessel.Id).ConfigureAwait(false);

                    AssertNotNull(reviewed, "Reviewed mission should still exist");
                    AssertEqual(MissionStatusEnum.Review, reviewed!.Status, "Reviewed stage should stop in Review");
                    AssertTrue(reviewed.RequiresReview, "Reviewed stage should carry the copied review gate");
                    AssertNotNull(reviewed.ReviewRequestedUtc, "Review-request time should be stamped");
                    AssertNotNull(downstream, "Downstream stage should still exist");
                    AssertEqual(MissionStatusEnum.Pending, downstream!.Status, "Downstream stage should remain blocked pending approval");
                    AssertNull(downstream.CaptainId, "Blocked downstream stage should not be assigned");
                    AssertNotNull(workerCaptain, "Worker captain should still exist");
                    AssertEqual(CaptainStateEnum.Idle, workerCaptain!.State, "Worker captain should be released while review is pending");
                    AssertEqual(0, docks.Count(d => d.Active), "Non-terminal review should not retain an active dock");
                }
            }));

            cases.Add(CaseAsync("approving_review_completes_stage_and_assigns_downstream", "Approving review completes reviewed stage and assigns downstream mission", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    ReviewScenario scenario = await CreateScenarioAsync(testDb.Driver, includeDownstreamStage: true).ConfigureAwait(false);

                    await scenario.Missions.HandleCompletionAsync(scenario.WorkerCaptain, scenario.WorkerMission.Id).ConfigureAwait(false);

                    Mission? beforeApprove = await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false);
                    AssertNotNull(beforeApprove, "Reviewed mission should be readable before approval");
                    string? branchName = beforeApprove!.BranchName;
                    beforeApprove.FailureReason = "stale failure";
                    await testDb.Driver.Missions.UpdateAsync(beforeApprove).ConfigureAwait(false);

                    // The person read an earlier result: the stage was sent back and ran again since.
                    OrganizationRefusedException moved = await ContactFixture.RefusedAsync<OrganizationRefusedException>(() => scenario.Missions.ApproveReviewAsync(scenario.WorkerMission.Id, "usr_reviewer", seenReviewUtc: beforeApprove.ReviewRequestedUtc!.Value.AddMinutes(-5))).ConfigureAwait(false);
                    AssertEqual("Stale", moved.Code);
                    await AssertThrowsAsync<OrganizationRefusedException>(() => scenario.Missions.DenyReviewAsync(scenario.WorkerMission.Id, "usr_reviewer", seenReviewUtc: beforeApprove.ReviewRequestedUtc!.Value.AddMinutes(-5))).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Review, (await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false))!.Status, "nothing was applied");

                    long wakesBefore = scenario.Admiral.DispatchWakeRequests;
                    await scenario.Missions.ApproveReviewAsync(scenario.WorkerMission.Id, "usr_reviewer", "Looks good", seenReviewUtc: beforeApprove.ReviewRequestedUtc).ConfigureAwait(false);
                    AssertTrue(scenario.Admiral.DispatchWakeRequests > wakesBefore, "approval wakes the dispatcher");
                    await scenario.Admiral.DispatchOnceAsync().ConfigureAwait(false);

                    Mission? approved = await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false);
                    Mission? downstream = await testDb.Driver.Missions.ReadAsync(scenario.DownstreamMission!.Id).ConfigureAwait(false);

                    AssertNotNull(approved, "Approved mission should still exist");
                    AssertEqual(MissionStatusEnum.Complete, approved!.Status, "Approved reviewed stage should complete");
                    AssertNull(approved.FailureReason, "approval clears the prior failure reason");
                    AssertEqual("usr_reviewer", approved.ReviewedByUserId, "Reviewer should be recorded");
                    AssertEqual("Looks good", approved.ReviewComment, "Approval comment should be recorded");

                    AssertNotNull(downstream, "Downstream stage should still exist");
                    AssertEqual(MissionStatusEnum.InProgress, downstream!.Status, "Approval should release the next stage");
                    AssertEqual(branchName, downstream.BranchName, "Downstream stage should inherit the reviewed branch");
                    AssertContains("## Prior Stage Output", Armada.Core.Services.MissionNotes.EffectiveDescription(downstream), "Downstream description should include prior-stage handoff");
                    AssertEqual(scenario.JudgeCaptain!.Id, downstream.CaptainId, "Judge stage should be assigned to the judge captain");
                }
            }));

            cases.Add(CaseAsync("denying_review_retries_same_stage_on_existing_branch", "Denying review retries same stage on existing branch with feedback", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    ReviewScenario scenario = await CreateScenarioAsync(testDb.Driver, includeDownstreamStage: true).ConfigureAwait(false);

                    await scenario.Missions.HandleCompletionAsync(scenario.WorkerCaptain, scenario.WorkerMission.Id).ConfigureAwait(false);

                    Mission? beforeDeny = await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false);
                    AssertNotNull(beforeDeny, "Reviewed mission should be readable before denial");
                    string? branchName = beforeDeny!.BranchName;

                    await scenario.Missions.DenyReviewAsync(scenario.WorkerMission.Id, "usr_reviewer", "Add tests before continuing").ConfigureAwait(false);

                    Mission? retried = await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false);
                    Mission? downstream = await testDb.Driver.Missions.ReadAsync(scenario.DownstreamMission!.Id).ConfigureAwait(false);

                    AssertNotNull(retried, "Retried mission should still exist");
                    AssertEqual(MissionStatusEnum.InProgress, retried!.Status, "Denied review should requeue and relaunch the same stage");
                    AssertEqual(branchName, retried.BranchName, "Retry should stay on the existing branch");
                    AssertEqual("usr_reviewer", retried.ReviewedByUserId, "Reviewer should be recorded");
                    AssertEqual("Add tests before continuing", retried.ReviewComment, "Denial comment should be recorded");
                    AssertContains("## Review Feedback", Armada.Core.Services.MissionNotes.EffectiveDescription(retried), "Retry description should embed review feedback");
                    AssertContains("Add tests before continuing", Armada.Core.Services.MissionNotes.EffectiveDescription(retried), "Retry description should include reviewer comment");
                    AssertNotNull(downstream, "Downstream stage should still exist");
                    AssertEqual(MissionStatusEnum.Pending, downstream!.Status, "Denied review should keep downstream work blocked");
                }
            }));

            cases.Add(CaseAsync("denying_review_can_fail_pipeline_and_cancel_downstream", "Denying review can fail pipeline and cancel downstream stages", TestTags.Negative, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    ReviewScenario scenario = await CreateScenarioAsync(
                        testDb.Driver,
                        includeDownstreamStage: true,
                        firstStageDenyAction: ReviewDenyActionEnum.FailPipeline).ConfigureAwait(false);

                    await scenario.Missions.HandleCompletionAsync(scenario.WorkerCaptain, scenario.WorkerMission.Id).ConfigureAwait(false);
                    await scenario.Missions.DenyReviewAsync(scenario.WorkerMission.Id, "usr_reviewer", "This plan is not acceptable").ConfigureAwait(false);

                    Mission? failed = await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false);
                    Mission? downstream = await testDb.Driver.Missions.ReadAsync(scenario.DownstreamMission!.Id).ConfigureAwait(false);
                    Voyage? voyage = await testDb.Driver.Voyages.ReadAsync(scenario.Voyage.Id).ConfigureAwait(false);

                    AssertNotNull(failed, "Failed reviewed mission should still exist");
                    AssertEqual(MissionStatusEnum.Failed, failed!.Status, "Denied review should fail the mission when configured");
                    AssertContains("Review denied", failed.FailureReason ?? "", "Failure reason should record the review denial");
                    AssertEqual(MissionFailureKindEnum.ReviewDenied, failed.FailureKind, "failure kind is recorded where the failure happens");
                    AssertNotNull(downstream, "Downstream stage should still exist");
                    AssertEqual(MissionStatusEnum.Cancelled, downstream!.Status, "Downstream work should be cancelled when the review gate fails the pipeline");
                    AssertNotNull(voyage, "Voyage should still exist");
                    AssertEqual(VoyageStatusEnum.Failed, voyage!.Status, "Voyage should fail when a review gate fails the pipeline");
                }
            }));

            cases.Add(CaseAsync("single_stage_reviewed_worker_retains_dock_until_approval_then_lands", "Single-stage reviewed Worker pipeline retains dock until approval and then lands", TestTags.Positive, async () =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync())
                {
                    ReviewScenario scenario = await CreateScenarioAsync(testDb.Driver, includeDownstreamStage: false).ConfigureAwait(false);

                    scenario.Missions.OnMissionComplete = async (mission, dock) =>
                    {
                        mission.Status = MissionStatusEnum.Complete;
                        mission.CompletedUtc = DateTime.UtcNow;
                        mission.LastUpdateUtc = DateTime.UtcNow;
                        await testDb.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
                    };

                    await scenario.Missions.HandleCompletionAsync(scenario.WorkerCaptain, scenario.WorkerMission.Id).ConfigureAwait(false);

                    Mission? awaitingApproval = await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false);
                    Dock? retainedDock = awaitingApproval?.DockId == null
                        ? null
                        : await testDb.Driver.Docks.ReadAsync(awaitingApproval.DockId).ConfigureAwait(false);

                    AssertNotNull(awaitingApproval, "Single-stage mission should still exist");
                    AssertEqual(MissionStatusEnum.Review, awaitingApproval!.Status, "Single-stage worker pipeline should honor the review gate");
                    AssertNotNull(retainedDock, "Terminal review should retain the dock until approval");
                    AssertTrue(retainedDock!.Active, "Retained dock should stay active while terminal review is pending");

                    await scenario.Missions.ApproveReviewAsync(scenario.WorkerMission.Id, "usr_reviewer", "Ship it").ConfigureAwait(false);

                    Mission? completed = await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false);
                    Dock? reclaimedDock = retainedDock == null
                        ? null
                        : await testDb.Driver.Docks.ReadAsync(retainedDock.Id).ConfigureAwait(false);

                    AssertNotNull(completed, "Approved single-stage mission should still exist");
                    AssertEqual(MissionStatusEnum.Complete, completed!.Status, "Approved terminal review should proceed through landing");
                    AssertNotNull(reclaimedDock, "Dock row should remain readable after reclaim");
                    AssertFalse(reclaimedDock!.Active, "Dock should be reclaimed after landing approval");
                }
            }));

            cases.Add(CaseAsync("approved_read_only_review_completes_without_landing", "An approved review of a mission that lands nothing completes it and never sends it to landing (AG-8.39)", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                ReviewScenario scenario = await CreateScenarioAsync(testDb.Driver, includeDownstreamStage: false).ConfigureAwait(false);
                Mission audit = scenario.WorkerMission;
                audit.Mode = MissionModeEnum.Audit;
                await testDb.Driver.Missions.UpdateAsync(audit).ConfigureAwait(false);
                int landings = 0;
                // A landing of no diff that leaves the mission as it found it, as the real one did for a release Verify.
                scenario.Missions.OnMissionComplete = (mission, dock) => { landings++; return Task.CompletedTask; };

                await scenario.Missions.HandleCompletionAsync(scenario.WorkerCaptain, audit.Id).ConfigureAwait(false);
                Mission held = (await testDb.Driver.Missions.ReadAsync(audit.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Review, held.Status, "the review gate holds the report");

                await scenario.Missions.ApproveReviewAsync(audit.Id, "usr_reviewer", "Fine").ConfigureAwait(false);
                Mission approved = (await testDb.Driver.Missions.ReadAsync(audit.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Complete, approved.Status, "the approval finishes a mission that has nothing to land: " + approved.FailureReason);
                AssertEqual(0, landings, "and never sends it to landing");
                AssertEqual("usr_reviewer", approved.ReviewedByUserId);
                if (held.DockId != null) AssertFalse((await testDb.Driver.Docks.ReadAsync(held.DockId).ConfigureAwait(false))!.Active, "its dock is reclaimed");
            }));

            cases.Add(CaseAsync("ungated_auto_land_hold_is_approvable", "A mission an older auto-land hold left in Review without a review gate can be approved, and lands (issue 124)", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                ReviewScenario scenario = await CreateScenarioAsync(testDb.Driver, includeDownstreamStage: false).ConfigureAwait(false);
                int landings = 0;
                scenario.Missions.OnMissionComplete = async (mission, dock) =>
                {
                    landings++;
                    mission.Status = MissionStatusEnum.Complete;
                    mission.CompletedUtc = DateTime.UtcNow;
                    mission.LastUpdateUtc = DateTime.UtcNow;
                    await testDb.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);
                };
                await scenario.Missions.HandleCompletionAsync(scenario.WorkerCaptain, scenario.WorkerMission.Id).ConfigureAwait(false);

                // What an auto-land hold before the fix left behind: Review with no gate, which approve refused.
                Mission stuck = (await testDb.Driver.Missions.ReadAsync(scenario.WorkerMission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Review, stuck.Status);
                stuck.RequiresReview = false;
                stuck.ReviewComment = "Auto-land held: no changes to land";
                await testDb.Driver.Missions.UpdateAsync(stuck).ConfigureAwait(false);

                await scenario.Missions.ApproveReviewAsync(stuck.Id, "usr_reviewer", "Land it").ConfigureAwait(false);
                Mission approved = (await testDb.Driver.Missions.ReadAsync(stuck.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Complete, approved.Status, "the approval lands it: " + approved.FailureReason);
                AssertEqual(1, landings, "through the landing");
                AssertEqual("usr_reviewer", approved.ReviewedByUserId);
            }));

            cases.Add(CaseAsync("overdue_review_keeps_a_decision_made_meanwhile", "A reviewer's decision made while the overdue reviews are handled is not overwritten", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync();
                ReviewScenario scenario = await CreateScenarioAsync(testDb.Driver, false).ConfigureAwait(false);
                for (int i = 0; i < 2; i++)
                    await testDb.Driver.Missions.CreateAsync(new Mission("Overdue " + i, "x") { VesselId = scenario.Vessel.Id, Status = MissionStatusEnum.Review, ReviewDeadlineUtc = DateTime.UtcNow.AddMinutes(-1) }).ConfigureAwait(false);
                using (SqliteConnection connection = new SqliteConnection(testDb.ConnectionString))
                {
                    // While one review is handled, the reviewer sends the other back for a retry.
                    await connection.OpenAsync().ConfigureAwait(false);
                    using SqliteCommand command = connection.CreateCommand();
                    command.CommandText = "CREATE TRIGGER decide_other_review AFTER INSERT ON events WHEN NEW.event_type = 'mission.review_overdue' AND (SELECT COUNT(*) FROM events WHERE event_type = 'mission.review_overdue') = 1 BEGIN "
                        + "UPDATE missions SET status = 'Pending', last_update_utc = strftime('%Y-%m-%dT%H:%M:%fZ', 'now', '+1 second') WHERE title LIKE 'Overdue %' AND id <> NEW.mission_id AND status = 'Review'; END;";
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }

                await scenario.Admiral.Recovery.RecoverOverdueReviewsAsync(CancellationToken.None).ConfigureAwait(false);
                List<Mission> after = (await testDb.Driver.Missions.EnumerateByVesselAsync(scenario.Vessel.Id).ConfigureAwait(false)).Where(m => m.Title.StartsWith("Overdue ", StringComparison.Ordinal)).ToList();
                AssertEqual(1, after.Count(m => m.Status == MissionStatusEnum.Review), "the unanswered review stays");
                AssertEqual(1, after.Count(m => m.Status == MissionStatusEnum.Pending), "the decided one keeps the reviewer's decision");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Review Gate Workflows",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static LoggingModule CreateLogging()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static ArmadaSettings CreateSettings()
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.DocksDirectory = Path.Combine(Path.GetTempPath(), "armada_review_docks_" + Guid.NewGuid().ToString("N"));
            settings.ReposDirectory = Path.Combine(Path.GetTempPath(), "armada_review_repos_" + Guid.NewGuid().ToString("N"));
            return settings;
        }

        private static async Task<ReviewScenario> CreateScenarioAsync(
            DatabaseDriver db,
            bool includeDownstreamStage,
            ReviewDenyActionEnum firstStageDenyAction = ReviewDenyActionEnum.RetryStage,
            RunApprovalOptions? approvalOptions = null)
        {
            LoggingModule logging = CreateLogging();
            ArmadaSettings settings = CreateSettings();
            DirCreatingGitService git = new DirCreatingGitService();
            IDockService dockService = new DockService(logging, db, settings, git);
            CaptainService captainService = new CaptainService(logging, db, settings, git, dockService);
            MissionService missionService = new MissionService(logging, db, settings, dockService, captainService, git: git);
            IVoyageService voyageService = new VoyageService(logging, db);
            AdmiralService admiralService = new AdmiralService(logging, db, settings, captainService, missionService, voyageService, dockService);

            int nextPid = 4000;
            captainService.OnLaunchAgent = (_, _, _) =>
            {
                nextPid++;
                return Task.FromResult(nextPid);
            };
            missionService.OnGetMissionOutput = _ => "reviewable stage output\n[ARMADA:RESULT] COMPLETE";

            Vessel vessel = new Vessel("review-vessel", "https://github.com/test/repo.git");
            vessel.LocalPath = TestTemp.NewDirectory("review_gate_bare");
            vessel.WorkingDirectory = TestTemp.NewDirectory("review_gate_work");
            vessel.DefaultBranch = "main";
            vessel = await db.Vessels.CreateAsync(vessel).ConfigureAwait(false);

            Captain workerCaptain = new Captain("review-worker");
            workerCaptain.State = CaptainStateEnum.Idle;
            workerCaptain.AllowedDuties = new List<DutyEnum> { DutyEnum.Build };
            workerCaptain = await db.Captains.CreateAsync(workerCaptain).ConfigureAwait(false);

            Captain? judgeCaptain = null;
            if (includeDownstreamStage)
            {
                judgeCaptain = new Captain("review-judge");
                judgeCaptain.State = CaptainStateEnum.Idle;
                judgeCaptain.AllowedDuties = new List<DutyEnum> { DutyEnum.Judge };
                judgeCaptain = await db.Captains.CreateAsync(judgeCaptain).ConfigureAwait(false);
            }

            Pipeline pipeline = new Pipeline(includeDownstreamStage ? "ReviewedPipeline" : "ReviewedWorkerOnly");
            pipeline.Stages = new List<PipelineStage>
            {
                new PipelineStage(1, "Worker")
                {
                    RequiresReview = true,
                    ReviewDenyAction = firstStageDenyAction
                }
            };
            if (includeDownstreamStage)
            {
                pipeline.Stages.Add(new PipelineStage(2, "Judge"));
            }

            pipeline = await db.Pipelines.CreateAsync(pipeline).ConfigureAwait(false);

            Voyage voyage = await admiralService.DispatchVoyageAsync(
                "Review Voyage",
                "Review workflow coverage",
                vessel.Id,
                new List<MissionDescription>
                {
                    new MissionDescription("Implement review gate", "Implement the requested change.")
                },
                pipeline.Id, approvalOptions: approvalOptions).ConfigureAwait(false);

            List<Mission> voyageMissions = await db.Missions.EnumerateByVoyageAsync(voyage.Id).ConfigureAwait(false);
            Mission workerMission = voyageMissions.First(m => String.Equals(m.EmployeeName ?? "Worker", "Worker", StringComparison.OrdinalIgnoreCase));
            Mission? downstreamMission = voyageMissions.FirstOrDefault(m => String.Equals(m.EmployeeName, "Judge", StringComparison.OrdinalIgnoreCase));

            Captain? assignedWorker = await db.Captains.ReadAsync(workerCaptain.Id).ConfigureAwait(false);
            AssertNotNull(assignedWorker, "Worker captain should be readable after dispatch");

            workerMission = await db.Missions.ReadAsync(workerMission.Id).ConfigureAwait(false)
                ?? throw new InvalidOperationException("Expected worker mission to be readable after dispatch.");

            if (includeDownstreamStage)
            {
                AssertNotNull(downstreamMission, "Downstream judge stage should exist");
            }

            return new ReviewScenario
            {
                Admiral = admiralService,
                Missions = missionService,
                Vessel = vessel,
                Voyage = voyage,
                WorkerCaptain = assignedWorker!,
                JudgeCaptain = judgeCaptain,
                WorkerMission = workerMission,
                DownstreamMission = downstreamMission
            };
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion

        #region Private-Types

        private sealed class ReviewScenario
        {
            public AdmiralService Admiral { get; set; } = null!;
            public MissionService Missions { get; set; } = null!;
            public Vessel Vessel { get; set; } = null!;
            public Voyage Voyage { get; set; } = null!;
            public Captain WorkerCaptain { get; set; } = null!;
            public Captain? JudgeCaptain { get; set; } = null;
            public Mission WorkerMission { get; set; } = null!;
            public Mission? DownstreamMission { get; set; } = null;
        }

        #endregion
    }
}
