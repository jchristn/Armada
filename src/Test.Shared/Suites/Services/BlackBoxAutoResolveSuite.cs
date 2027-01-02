namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Black box entries of a mission that later completes are resolved by the system (BlackBoxCompletionResolver), and
    /// recovery paths that target a mission no longer in a failed state are shown as not applicable.
    /// </summary>
    public sealed class BlackBoxAutoResolveSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.BlackBoxAutoResolve";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("unconfirmed_stop_resolved_when_mission_completes", "An open UnconfirmedStop entry is resolved by the system when its mission completes, with the completion time and commit, once", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                ArmadaSettings settings = BlackBoxTestKit.Settings();
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver, settings);
                Mission mission = await BlackBoxTestKit.FailedMissionAsync(t.Driver, null, null, MissionFailureKindEnum.Infra, "Recovery deferred: the previous job has not confirmed its exit.", MissionStatusEnum.InProgress).ConfigureAwait(false);
                string id = (await bb.Capture.RecordMissionFailureAsync(mission, MissionStatusEnum.InProgress, BlackBoxStepEnum.UnconfirmedStop).ConfigureAwait(false))!;
                await bb.Pipeline.ProcessAsync(id).ConfigureAwait(false);

                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "nothing to resolve before the mission completes");
                DateTime completed = await CompleteAsync(t, mission, "abc1234", "mission.completed", null).ConfigureAwait(false);

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "the open entry is resolved");
                BlackBoxEntry entry = (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!;
                AssertEqual(BlackBoxResolutionEnum.Resolved, entry.Resolution);
                AssertEqual("Mission completed after this failure at " + completed.ToString("u") + "; commit abc1234.", entry.ResolutionNote);
                AssertNotNull(entry.ResolvedUtc, "resolution time");
                AssertEqual(BlackBoxRetentionPolicy.ComputeExpiry(entry, settings.BlackBox.Retention, null), entry.ExpiresUtc, "expiry recomputed for the resolved entry");
                EnumerationResult<BlackBoxNote> notes = await t.Driver.BlackBoxNotes.EnumerateAsync(id, new EnumerationQuery()).ConfigureAwait(false);
                AssertTrue(notes.Objects.Any(n => n.AuthorKind == BlackBoxNoteAuthorKindEnum.System && n.Body == entry.ResolutionNote), "a System note records why");
                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "an entry is closed once");
            }));

            cases.Add(Case("landing_failed_reconciled_resolved_with_landing_commit", "A LandingFailed entry is resolved when the landing is reconciled to Complete, naming the commit the work landed as", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission mission = await BlackBoxTestKit.FailedMissionAsync(t.Driver, null, null, MissionFailureKindEnum.Infra, "Landing refused: dirty checkout", MissionStatusEnum.LandingFailed).ConfigureAwait(false);
                string id = (await bb.Capture.RecordMissionFailureAsync(mission, MissionStatusEnum.WorkProduced, BlackBoxStepEnum.DirtyCheckout).ConfigureAwait(false))!;
                LandingReconciliationEvidence evidence = new LandingReconciliationEvidence { MissionId = mission.Id, EvidenceCommit = "fff9999", TargetRef = "origin/main" };
                await CompleteAsync(t, mission, "abc1234", "mission.landing_reconciled", JsonSerializer.Serialize(evidence)).ConfigureAwait(false);

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                BlackBoxEntry entry = (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!;
                AssertEqual(BlackBoxResolutionEnum.Resolved, entry.Resolution);
                AssertContains("; commit abc1234; landed as fff9999.", entry.ResolutionNote ?? "");
            }));

            cases.Add(Case("operator_resolution_is_kept", "An entry the operator already resolved is not changed when the mission completes", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission mission = await BlackBoxTestKit.FailedMissionAsync(t.Driver).ConfigureAwait(false);
                string id = (await bb.Capture.RecordMissionFailureAsync(mission, MissionStatusEnum.InProgress, BlackBoxStepEnum.ScopeViolation).ConfigureAwait(false))!;
                await bb.Service.ResolveAsync(BlackBoxTestKit.Admin(), id, new BlackBoxResolveRequest { Resolution = BlackBoxResolutionEnum.WontFix, Note = "operator decision" }).ConfigureAwait(false);
                await CompleteAsync(t, mission, "abc1234", "mission.completed", null).ConfigureAwait(false);

                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "the operator's resolution stands");
                BlackBoxEntry entry = (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!;
                AssertEqual(BlackBoxResolutionEnum.WontFix, entry.Resolution);
                AssertEqual("operator decision", entry.ResolutionNote);
            }));

            cases.Add(Case("pinned_entry_is_resolved_and_stays_pinned", "A pinned open entry is resolved when the mission completes and stays pinned", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission mission = await BlackBoxTestKit.FailedMissionAsync(t.Driver, null, null, MissionFailureKindEnum.Infra, "stop not confirmed", MissionStatusEnum.InProgress).ConfigureAwait(false);
                string id = (await bb.Capture.RecordMissionFailureAsync(mission, MissionStatusEnum.InProgress, BlackBoxStepEnum.UnconfirmedStop).ConfigureAwait(false))!;
                await bb.Service.PinAsync(BlackBoxTestKit.Admin(), id, true).ConfigureAwait(false);
                await CompleteAsync(t, mission, null, "mission.completed", null).ConfigureAwait(false);

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                BlackBoxEntry entry = (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!;
                AssertEqual(BlackBoxResolutionEnum.Resolved, entry.Resolution);
                AssertTrue(entry.Pinned, "still pinned");
                AssertContains("commit unknown", entry.ResolutionNote ?? "", "a mission without a recorded commit says so");
            }));

            cases.Add(Case("mission_not_complete_is_not_resolved", "A completion event for a mission that is not Complete resolves nothing", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission mission = await BlackBoxTestKit.FailedMissionAsync(t.Driver, null, null, MissionFailureKindEnum.Infra, "stop not confirmed", MissionStatusEnum.InProgress).ConfigureAwait(false);
                string id = (await bb.Capture.RecordMissionFailureAsync(mission, MissionStatusEnum.InProgress, BlackBoxStepEnum.UnconfirmedStop).ConfigureAwait(false))!;
                await t.Driver.Events.CreateAsync(new ArmadaEvent("mission.completed", "Mission completed") { MissionId = mission.Id, EntityType = "mission", EntityId = mission.Id }).ConfigureAwait(false);

                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                AssertEqual(BlackBoxResolutionEnum.Open, (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!.Resolution);
            }));

            cases.Add(Case("settled_stage_entry_is_closed", "The open entry of a stage settled by PipelineStageSettler is closed, although no completion event exists, and no mission event is written", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stage = await SettledStageAsync(t, async (Mission running) =>
                {
                    await t.Driver.BlackBoxEntries.CreateAsync(BlackBoxTestKit.Entry(null, running.Id, DateTime.UtcNow.AddMinutes(-5))).ConfigureAwait(false);
                    AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "nothing to close while the stage is WorkProduced");
                }).ConfigureAwait(false);
                List<string> eventsBefore = (await t.Driver.Events.EnumerateByMissionAsync(stage.Id).ConfigureAwait(false)).Select(e => e.Id).ToList();
                foreach (string completion in new[] { "mission.completed", "mission.landing_reconciled" })
                    AssertEqual(0, (await t.Driver.Events.EnumerateByTypeAsync(completion).ConfigureAwait(false)).Count, "no " + completion + " event exists");

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "the entry of the settled stage is closed");
                BlackBoxEntry entry = (await EntriesAsync(t, stage.Id).ConfigureAwait(false)).Single();
                AssertEqual(BlackBoxResolutionEnum.Resolved, entry.Resolution);
                AssertEqual("Mission completed after this failure at " + stage.CompletedUtc!.Value.ToString("u") + "; commit abc1234.", entry.ResolutionNote);
                EnumerationResult<BlackBoxNote> notes = await t.Driver.BlackBoxNotes.EnumerateAsync(entry.Id, new EnumerationQuery()).ConfigureAwait(false);
                AssertEqual(1, notes.Objects.Count(n => n.AuthorKind == BlackBoxNoteAuthorKindEnum.System && n.Body == entry.ResolutionNote), "one System note");
                AssertEqual(String.Join(",", eventsBefore), String.Join(",", (await t.Driver.Events.EnumerateByMissionAsync(stage.Id).ConfigureAwait(false)).Select(e => e.Id)), "no mission event is written for a stage");
                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "an entry is closed once");
            }));

            cases.Add(Case("blocked_verifier_sent_back_is_closed_once_settled", "The entry of a blocked verifier that was sent back to its Worker is closed once the stage is settled, although it was captured after the stage's failure time", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                MissionService missions = CreateMissionService(t);
                Voyage voyage = await t.Driver.Voyages.CreateAsync(new Voyage("blocked") { Status = VoyageStatusEnum.Failed }).ConfigureAwait(false);
                Mission worker = await t.Driver.Missions.CreateAsync(new Mission("[Worker] Task", "Do it.") { VoyageId = voyage.Id, EmployeeName = "Worker", Status = MissionStatusEnum.WorkProduced, BranchName = "armada/blocked" }).ConfigureAwait(false);
                DateTime failedUtc = DateTime.UtcNow.AddMinutes(-10);
                Mission tester = await t.Driver.Missions.CreateAsync(new Mission("[Test Engineer] Task", "Verify.")
                {
                    VoyageId = voyage.Id, EmployeeName = "Test Engineer", Status = MissionStatusEnum.Failed, BranchName = "armada/blocked", DependsOnMissionId = worker.Id, CommitHash = "abc1234",
                    CompletedUtc = failedUtc, FailureKind = MissionFailureKindEnum.JudgeRejected, FailureReason = "blocked", AgentOutput = "## Affected Case\nFile: src/a.cs:1\nwrong\n" + VerifierContract.BlockedMarker
                }).ConfigureAwait(false);
                string id = await FailedEntryAsync(t, tester.Id, failedUtc.AddMilliseconds(8)).ConfigureAwait(false);

                await missions.RestartAsync(tester).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.WorkProduced, (await t.Driver.Missions.ReadAsync(tester.Id).ConfigureAwait(false))!.Status, "the blocked stage keeps its finding as produced work");
                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "the rework has not finished");

                List<Mission> voyageMissions = await t.Driver.Missions.EnumerateByVoyageAsync(voyage.Id).ConfigureAwait(false);
                DateTime settleStart = DateTime.UtcNow;
                await PipelineStageSettler.SettleAsync(t.Driver, voyageMissions).ConfigureAwait(false);
                Mission settled = (await t.Driver.Missions.ReadAsync(tester.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Complete, settled.Status);
                AssertTrue(settled.CompletedUtc!.Value >= settleStart.AddSeconds(-1), "the completion time is the settlement, not the failure: " + settled.CompletedUtc.Value.ToString("O"));

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                BlackBoxEntry entry = (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!;
                AssertEqual(BlackBoxResolutionEnum.Resolved, entry.Resolution);
                AssertEqual("Mission completed after this failure at " + settled.CompletedUtc.Value.ToString("u") + "; commit abc1234.", entry.ResolutionNote);
            }));

            cases.Add(Case("entry_captured_during_review_is_closed_after_approval", "An entry captured while a stage waited for its review is closed once the approval completes the stage", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                MissionService missions = CreateMissionService(t);
                Voyage voyage = await t.Driver.Voyages.CreateAsync(new Voyage("review") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
                DateTime producedUtc = DateTime.UtcNow.AddMinutes(-10);
                Mission stage = await t.Driver.Missions.CreateAsync(new Mission("[Worker] Task", "Do it.") { VoyageId = voyage.Id, EmployeeName = "Worker", Status = MissionStatusEnum.Review, RequiresReview = true, CompletedUtc = producedUtc, CommitHash = "abc1234" }).ConfigureAwait(false);
                await t.Driver.Missions.CreateAsync(new Mission("[Judge] Task", "Review.") { VoyageId = voyage.Id, EmployeeName = "Judge", Status = MissionStatusEnum.Pending, DependsOnMissionId = stage.Id }).ConfigureAwait(false);
                BlackBoxEntry held = BlackBoxTestKit.Entry(null, stage.Id, producedUtc.AddMinutes(5));
                held.Step = BlackBoxStepEnum.UnconfirmedStop;
                held.StatusBefore = "Review";
                held.StatusAfter = "Review";
                string id = (await t.Driver.BlackBoxEntries.CreateAsync(held).ConfigureAwait(false)).Id;

                await missions.ApproveReviewAsync(stage.Id, "usr_reviewer").ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Complete, (await t.Driver.Missions.ReadAsync(stage.Id).ConfigureAwait(false))!.Status);
                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                AssertEqual(BlackBoxResolutionEnum.Resolved, (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!.Resolution);
            }));

            cases.Add(Case("stored_failure_time_still_closes", "A mission stored Complete with the time of its failure has that failure's entry closed with the time of its last change, once, also after later changes of the mission", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                DateTime failedUtc = DateTime.UtcNow.AddDays(-1);
                Mission stored = await t.Driver.Missions.CreateAsync(new Mission("tester", "t") { Status = MissionStatusEnum.Complete, CompletedUtc = failedUtc, CommitHash = "abc1234" }).ConfigureAwait(false);
                stored = (await t.Driver.Missions.ReadAsync(stored.Id).ConfigureAwait(false))!;
                string id = await FailedEntryAsync(t, stored.Id, failedUtc.AddMilliseconds(8)).ConfigureAwait(false);
                BlackBoxEntry late = BlackBoxTestKit.Entry(null, stored.Id, failedUtc.AddMinutes(1));
                late.StatusAfter = "Complete";
                string lateId = (await t.Driver.BlackBoxEntries.CreateAsync(late).ConfigureAwait(false)).Id;
                string newerId = await FailedEntryAsync(t, stored.Id, stored.LastUpdateUtc.AddHours(1)).ConfigureAwait(false);

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                BlackBoxEntry entry = (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!;
                AssertEqual(BlackBoxResolutionEnum.Resolved, entry.Resolution);
                AssertEqual("Mission completed after this failure at " + stored.LastUpdateUtc.ToString("u") + "; commit abc1234.", entry.ResolutionNote);
                AssertEqual(BlackBoxResolutionEnum.Open, (await t.Driver.BlackBoxEntries.ReadAsync(lateId).ConfigureAwait(false))!.Resolution, "captured when the mission was already Complete");
                AssertEqual(BlackBoxResolutionEnum.Open, (await t.Driver.BlackBoxEntries.ReadAsync(newerId).ConfigureAwait(false))!.Resolution, "captured after the last change of the mission");

                await bb.Service.ResolveAsync(BlackBoxTestKit.Admin(), id, new BlackBoxResolveRequest { Resolution = BlackBoxResolutionEnum.Open }).ConfigureAwait(false);
                stored.LastUpdateUtc = DateTime.UtcNow.AddMinutes(5);
                await t.Driver.Missions.UpdateAsync(stored).ConfigureAwait(false);
                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "the operator's decision to reopen stands after a later change of the mission");
            }));

            cases.Add(Case("each_entry_names_its_own_completion_time", "In one pass over one mission, an entry from before the stored completion time names that time and one from the failure behind it names the last change", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                DateTime failedUtc = DateTime.UtcNow.AddDays(-1);
                Mission stored = await t.Driver.Missions.CreateAsync(new Mission("tester", "t") { Status = MissionStatusEnum.Complete, CompletedUtc = failedUtc, CommitHash = "abc1234" }).ConfigureAwait(false);
                stored = (await t.Driver.Missions.ReadAsync(stored.Id).ConfigureAwait(false))!;
                string earlierId = await FailedEntryAsync(t, stored.Id, failedUtc.AddMinutes(-5)).ConfigureAwait(false);
                string failureId = await FailedEntryAsync(t, stored.Id, failedUtc.AddMilliseconds(8)).ConfigureAwait(false);

                AssertEqual(2, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                AssertEqual("Mission completed after this failure at " + stored.CompletedUtc!.Value.ToString("u") + "; commit abc1234.", (await t.Driver.BlackBoxEntries.ReadAsync(earlierId).ConfigureAwait(false))!.ResolutionNote);
                AssertEqual("Mission completed after this failure at " + stored.LastUpdateUtc.ToString("u") + "; commit abc1234.", (await t.Driver.BlackBoxEntries.ReadAsync(failureId).ConfigureAwait(false))!.ResolutionNote);
            }));

            cases.Add(Case("entry_captured_at_the_last_change_is_the_boundary", "An entry that saw the mission Failed is closed when captured exactly at the mission's last change, and stays Open when captured one millisecond later", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stored = await t.Driver.Missions.CreateAsync(new Mission("tester", "t") { Status = MissionStatusEnum.Complete, CompletedUtc = DateTime.UtcNow.AddDays(-1), CommitHash = "abc1234" }).ConfigureAwait(false);
                stored = (await t.Driver.Missions.ReadAsync(stored.Id).ConfigureAwait(false))!;
                string atId = await FailedEntryAsync(t, stored.Id, stored.LastUpdateUtc).ConfigureAwait(false);
                string behindId = await FailedEntryAsync(t, stored.Id, stored.LastUpdateUtc.AddMilliseconds(1)).ConfigureAwait(false);

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                AssertEqual(BlackBoxResolutionEnum.Resolved, (await t.Driver.BlackBoxEntries.ReadAsync(atId).ConfigureAwait(false))!.Resolution);
                BlackBoxEntry behind = (await t.Driver.BlackBoxEntries.ReadAsync(behindId).ConfigureAwait(false))!;
                AssertEqual(BlackBoxResolutionEnum.Open, behind.Resolution);
                AssertNull(behind.ResolutionNote, "no note on an entry that stays Open");
            }));

            cases.Add(Case("second_failure_is_closed_by_the_second_completion", "A mission that completed, failed again and completed again has the entry of the second failure closed, and a reopened entry of the first failure closed for the new completion", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                DateTime firstUtc = DateTime.UtcNow.AddHours(-2);
                Mission mission = await t.Driver.Missions.CreateAsync(new Mission("twice", "t") { Status = MissionStatusEnum.Complete, CompletedUtc = firstUtc, CommitHash = "abc1234" }).ConfigureAwait(false);
                string firstId = await FailedEntryAsync(t, mission.Id, firstUtc.AddMinutes(-1)).ConfigureAwait(false);
                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                await bb.Service.ResolveAsync(BlackBoxTestKit.Admin(), firstId, new BlackBoxResolveRequest { Resolution = BlackBoxResolutionEnum.Open }).ConfigureAwait(false);

                Mission again = (await t.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                again.Status = MissionStatusEnum.Failed;
                again.CompletedUtc = firstUtc.AddMinutes(30);
                AssertTrue(await t.Driver.Missions.TryUpdateIfStatusAsync(again, new[] { MissionStatusEnum.Complete }).ConfigureAwait(false), "an approved stage whose handoff failed goes from Complete to Failed");
                string secondId = await FailedEntryAsync(t, mission.Id, firstUtc.AddMinutes(30)).ConfigureAwait(false);
                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "the mission is Failed");

                DateTime completedUtc = await CompleteAsync(t, mission, "def5678", null, null).ConfigureAwait(false);
                AssertEqual(2, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                string note = "Mission completed after this failure at " + completedUtc.ToString("u") + "; commit def5678.";
                foreach (string id in new[] { firstId, secondId })
                {
                    BlackBoxEntry entry = (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!;
                    AssertEqual(BlackBoxResolutionEnum.Resolved, entry.Resolution);
                    AssertEqual(note, entry.ResolutionNote);
                }
            }));

            cases.Add(Case("entry_after_completion_stays_open", "An entry captured after the completion stays Open; an earlier one of the same mission is closed", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stage = await SettledStageAsync(t, null).ConfigureAwait(false);
                BlackBoxEntry before = await t.Driver.BlackBoxEntries.CreateAsync(BlackBoxTestKit.Entry(null, stage.Id, stage.CompletedUtc!.Value.AddMinutes(-1))).ConfigureAwait(false);
                BlackBoxEntry after = await t.Driver.BlackBoxEntries.CreateAsync(BlackBoxTestKit.Entry(null, stage.Id, stage.CompletedUtc!.Value.AddMinutes(1))).ConfigureAwait(false);

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "a later pass does not close it either");
                AssertEqual(BlackBoxResolutionEnum.Resolved, (await t.Driver.BlackBoxEntries.ReadAsync(before.Id).ConfigureAwait(false))!.Resolution);
                BlackBoxEntry kept = (await t.Driver.BlackBoxEntries.ReadAsync(after.Id).ConfigureAwait(false))!;
                AssertEqual(BlackBoxResolutionEnum.Open, kept.Resolution);
                AssertNull(kept.ResolutionNote, "no note on an entry that stays Open");
            }));

            cases.Add(Case("operator_resolution_on_settled_stage_is_kept", "An entry an operator resolved keeps its resolution, note and time when its stage is settled", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stage = await SettledStageAsync(t, null).ConfigureAwait(false);
                DateTime captured = stage.CompletedUtc!.Value.AddMinutes(-1);
                string decided = (await t.Driver.BlackBoxEntries.CreateAsync(BlackBoxTestKit.Entry(null, stage.Id, captured)).ConfigureAwait(false)).Id;
                string open = (await t.Driver.BlackBoxEntries.CreateAsync(BlackBoxTestKit.Entry(null, stage.Id, captured)).ConfigureAwait(false)).Id;
                BlackBoxEntry expected = await bb.Service.ResolveAsync(BlackBoxTestKit.Admin(), decided, new BlackBoxResolveRequest { Resolution = BlackBoxResolutionEnum.WontFix, Note = "operator decision" }).ConfigureAwait(false);

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "only the Open entry is closed");
                AssertEqual(BlackBoxResolutionEnum.Resolved, (await t.Driver.BlackBoxEntries.ReadAsync(open).ConfigureAwait(false))!.Resolution);
                BlackBoxEntry entry = (await t.Driver.BlackBoxEntries.ReadAsync(decided).ConfigureAwait(false))!;
                AssertEqual(BlackBoxResolutionEnum.WontFix, entry.Resolution);
                AssertEqual("operator decision", entry.ResolutionNote);
                AssertEqual(expected.ResolvedUtc, entry.ResolvedUtc);
                AssertEqual(0, (await t.Driver.BlackBoxNotes.EnumerateAsync(decided, new EnumerationQuery()).ConfigureAwait(false)).Objects.Count, "no note is added");
            }));

            cases.Add(Case("entry_reopened_by_an_operator_stays_open", "An entry closed by the system and reopened by an operator is not closed again for the same completion", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stage = await SettledStageAsync(t, null).ConfigureAwait(false);
                await CreateEntriesAsync(t, stage.Id, stage.CompletedUtc!.Value.AddMinutes(-1), 1).ConfigureAwait(false);
                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                string id = (await EntriesAsync(t, stage.Id).ConfigureAwait(false)).Single().Id;
                await bb.Service.ResolveAsync(BlackBoxTestKit.Admin(), id, new BlackBoxResolveRequest { Resolution = BlackBoxResolutionEnum.Open }).ConfigureAwait(false);

                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "the operator's decision to reopen stands");
                AssertEqual(1L, await OpenCountAsync(t, stage.Id).ConfigureAwait(false));
            }));

            cases.Add(Case("pass_is_limited_and_the_next_continues", "One pass handles at most MaxEntriesPerPass entries; the next pass closes the rest and nothing is deleted", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stage = await SettledStageAsync(t, null).ConfigureAwait(false);
                int total = BlackBoxCompletionResolver.MaxEntriesPerPass + 3;
                await CreateEntriesAsync(t, stage.Id, stage.CompletedUtc!.Value.AddHours(-1), total).ConfigureAwait(false);

                AssertEqual(BlackBoxCompletionResolver.MaxEntriesPerPass, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "the first pass stops at the limit");
                AssertEqual(3L, await OpenCountAsync(t, stage.Id).ConfigureAwait(false));
                AssertEqual(3, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "the next pass closes the rest");
                AssertEqual(0, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                AssertEqual(total, (await EntriesAsync(t, stage.Id).ConfigureAwait(false)).Count, "every entry is still there");
            }));

            cases.Add(Case("entries_that_cannot_be_closed_do_not_block", "A full pass of entries that cannot be closed does not keep a later one from being reached, and they are looked at again once their mission completes", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission failed = await BlackBoxTestKit.FailedMissionAsync(t.Driver).ConfigureAwait(false);
                Mission early = await BlackBoxTestKit.FailedMissionAsync(t.Driver, null, null, null, "", MissionStatusEnum.Complete).ConfigureAwait(false);
                early.CompletedUtc = DateTime.UtcNow.AddDays(-2);
                await t.Driver.Missions.UpdateAsync(early).ConfigureAwait(false);
                int half = BlackBoxCompletionResolver.MaxEntriesPerPass / 2;
                await CreateEntriesAsync(t, failed.Id, DateTime.UtcNow.AddHours(-3), half).ConfigureAwait(false);
                await CreateEntriesAsync(t, early.Id, DateTime.UtcNow.AddHours(-2), half).ConfigureAwait(false);
                Mission stage = await SettledStageAsync(t, null).ConfigureAwait(false);
                await CreateEntriesAsync(t, stage.Id, stage.CompletedUtc!.Value.AddMinutes(-10), 1).ConfigureAwait(false);

                int closed = await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false) + await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false);
                AssertEqual(1, closed, "the entry behind a full pass is reached by the second pass");
                AssertEqual(0L, await OpenCountAsync(t, stage.Id).ConfigureAwait(false));
                AssertEqual((long)half, await OpenCountAsync(t, failed.Id).ConfigureAwait(false), "the mission is not Complete");
                AssertEqual((long)half, await OpenCountAsync(t, early.Id).ConfigureAwait(false), "captured after the completion");

                await CompleteAsync(t, failed, "abc1234", null, null).ConfigureAwait(false);
                closed = await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false) + await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false);
                AssertEqual(half, closed, "the walk starts again and closes them");
                AssertEqual((long)half, await OpenCountAsync(t, early.Id).ConfigureAwait(false));
            }));

            cases.Add(Case("entries_with_one_capture_time_are_all_reached", "Entries captured at the same instant on both sides of a page boundary are each closed exactly once", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stage = await SettledStageAsync(t, null).ConfigureAwait(false);
                DateTime captured = stage.CompletedUtc!.Value.AddMinutes(-1);
                const int total = 103;
                for (int i = 0; i < total; i++) await t.Driver.BlackBoxEntries.CreateAsync(BlackBoxTestKit.Entry(null, stage.Id, captured)).ConfigureAwait(false);

                AssertEqual(total, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false), "no entry is skipped or repeated at the page boundary");
                AssertEqual(0L, await OpenCountAsync(t, stage.Id).ConfigureAwait(false));
            }));

            cases.Add(Case("entry_without_a_mission_row_does_not_block", "An entry whose mission no longer exists and a voyage entry stay Open, and the entries behind them are closed", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stage = await SettledStageAsync(t, null).ConfigureAwait(false);
                DateTime captured = stage.CompletedUtc!.Value.AddHours(-1);
                string orphan = (await t.Driver.BlackBoxEntries.CreateAsync(BlackBoxTestKit.Entry(null, "msn_gone", captured)).ConfigureAwait(false)).Id;
                BlackBoxEntry voyageEntry = BlackBoxTestKit.Entry(null, null, captured);
                voyageEntry.SubjectType = BlackBoxSubjectTypeEnum.Voyage;
                voyageEntry.VoyageId = stage.VoyageId;
                string ofVoyage = (await t.Driver.BlackBoxEntries.CreateAsync(voyageEntry).ConfigureAwait(false)).Id;
                await CreateEntriesAsync(t, stage.Id, captured.AddMinutes(1), 1).ConfigureAwait(false);

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                AssertEqual(0L, await OpenCountAsync(t, stage.Id).ConfigureAwait(false));
                foreach (string id in new[] { orphan, ofVoyage })
                    AssertEqual(BlackBoxResolutionEnum.Open, (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!.Resolution);
            }));

            cases.Add(Case("unreadable_landing_evidence_still_closes", "A landing_reconciled event with a payload that is not valid JSON does not stop the closing; the note names no landing commit", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission mission = await BlackBoxTestKit.FailedMissionAsync(t.Driver, null, null, MissionFailureKindEnum.Infra, "Landing refused", MissionStatusEnum.LandingFailed).ConfigureAwait(false);
                await CreateEntriesAsync(t, mission.Id, DateTime.UtcNow.AddMinutes(-1), 1).ConfigureAwait(false);
                DateTime completed = await CompleteAsync(t, mission, "abc1234", "mission.landing_reconciled", "{not json").ConfigureAwait(false);

                AssertEqual(1, await bb.Insights.Completions.RunOnceAsync().ConfigureAwait(false));
                AssertEqual("Mission completed after this failure at " + completed.ToString("u") + "; commit abc1234.", (await EntriesAsync(t, mission.Id).ConfigureAwait(false)).Single().ResolutionNote);
            }));

            cases.Add(Case("operator_resolution_during_the_pass_is_kept", "An entry an operator resolves after the pass read its page keeps the operator's resolution and gets no note", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stage = await SettledStageAsync(t, null).ConfigureAwait(false);
                DateTime captured = stage.CompletedUtc!.Value.AddMinutes(-5);
                await CreateEntriesAsync(t, stage.Id, captured, 1).ConfigureAwait(false);
                string decided = (await t.Driver.BlackBoxEntries.CreateAsync(BlackBoxTestKit.Entry(null, stage.Id, captured.AddMinutes(1))).ConfigureAwait(false)).Id;
                int calls = 0;
                IBlackBoxService service = ResolveHookProxy.Create(bb.Service, async (string id) =>
                {
                    if (++calls == 1) await bb.Service.ResolveAsync(BlackBoxTestKit.Admin(), decided, new BlackBoxResolveRequest { Resolution = BlackBoxResolutionEnum.WontFix, Note = "operator decision" }).ConfigureAwait(false);
                });

                AssertEqual(1, await new BlackBoxCompletionResolver(t.Driver, service, BlackBoxTestKit.Logging()).RunOnceAsync().ConfigureAwait(false));
                AssertEqual(1, calls, "the resolver asks for the first entry only");
                BlackBoxEntry entry = (await t.Driver.BlackBoxEntries.ReadAsync(decided).ConfigureAwait(false))!;
                AssertEqual(BlackBoxResolutionEnum.WontFix, entry.Resolution);
                AssertEqual("operator decision", entry.ResolutionNote);
                AssertEqual(0, (await t.Driver.BlackBoxNotes.EnumerateAsync(decided, new EnumerationQuery()).ConfigureAwait(false)).Objects.Count, "no note is added");
            }));

            cases.Add(Case("one_failing_entry_does_not_stop_the_pass", "An entry that cannot be written stays Open, the entries behind it are closed, and a later pass closes it", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stage = await SettledStageAsync(t, null).ConfigureAwait(false);
                await CreateEntriesAsync(t, stage.Id, stage.CompletedUtc!.Value.AddMinutes(-5), 3).ConfigureAwait(false);
                int calls = 0;
                IBlackBoxService service = ResolveHookProxy.Create(bb.Service, (string id) => ++calls == 1 ? Task.FromException(new InvalidOperationException("store unavailable")) : Task.CompletedTask);
                BlackBoxCompletionResolver resolver = new BlackBoxCompletionResolver(t.Driver, service, BlackBoxTestKit.Logging());

                AssertEqual(2, await resolver.RunOnceAsync().ConfigureAwait(false), "the other entries are closed");
                AssertEqual(1L, await OpenCountAsync(t, stage.Id).ConfigureAwait(false));
                AssertEqual(1, await resolver.RunOnceAsync().ConfigureAwait(false), "the failed entry is tried again");
                AssertEqual(0L, await OpenCountAsync(t, stage.Id).ConfigureAwait(false));
            }));

            cases.Add(Case("cancelled_pass_stops_and_the_next_finishes", "A pass cancelled between two entries throws, closes nothing more, releases its lock, and the next pass closes the rest", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission stage = await SettledStageAsync(t, null).ConfigureAwait(false);
                await CreateEntriesAsync(t, stage.Id, stage.CompletedUtc!.Value.AddMinutes(-5), 3).ConfigureAwait(false);
                using CancellationTokenSource stop = new CancellationTokenSource();
                int calls = 0;
                IBlackBoxService service = ResolveHookProxy.Create(bb.Service, (string id) =>
                {
                    if (++calls != 2) return Task.CompletedTask;
                    stop.Cancel();
                    return Task.FromCanceled(stop.Token);
                });
                BlackBoxCompletionResolver resolver = new BlackBoxCompletionResolver(t.Driver, service, BlackBoxTestKit.Logging());

                bool cancelled = false;
                try { await resolver.RunOnceAsync(stop.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) { cancelled = true; }
                AssertTrue(cancelled, "the cancellation reaches the caller");
                AssertEqual(2L, await OpenCountAsync(t, stage.Id).ConfigureAwait(false), "only the entry before the cancellation is closed");
                AssertEqual(2, await resolver.RunOnceAsync().WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false), "the next pass runs and closes the rest");
            }));

            cases.Add(Case("insight_pass_runs_the_resolver", "The insight worker's pass resolves entries of completed missions", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission mission = await BlackBoxTestKit.FailedMissionAsync(t.Driver, null, null, MissionFailureKindEnum.Infra, "stop not confirmed", MissionStatusEnum.InProgress).ConfigureAwait(false);
                string id = (await bb.Capture.RecordMissionFailureAsync(mission, MissionStatusEnum.InProgress, BlackBoxStepEnum.UnconfirmedStop).ConfigureAwait(false))!;
                await CompleteAsync(t, mission, "abc1234", "mission.completed", null).ConfigureAwait(false);

                await bb.Insights.Background.RunOnceAsync().ConfigureAwait(false);
                AssertEqual(BlackBoxResolutionEnum.Resolved, (await t.Driver.BlackBoxEntries.ReadAsync(id).ConfigureAwait(false))!.Resolution);
            }));

            cases.Add(Case("restart_not_applicable_once_complete", "After the mission completes, the brief and the analysis show the restart path as not applicable instead of recommending it", TestTags.Positive, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission mission = await BlackBoxTestKit.FailedMissionAsync(t.Driver, null, null, MissionFailureKindEnum.Infra, "stop not confirmed", MissionStatusEnum.InProgress).ConfigureAwait(false);
                string id = (await bb.Capture.RecordMissionFailureAsync(mission, MissionStatusEnum.InProgress, BlackBoxStepEnum.UnconfirmedStop).ConfigureAwait(false))!;
                await bb.Pipeline.ProcessAsync(id).ConfigureAwait(false);
                await CompleteAsync(t, mission, "abc1234", "mission.completed", null).ConfigureAwait(false);

                BlackBoxEntry entry = await bb.Service.GetEntryAsync(BlackBoxTestKit.Admin(), id).ConfigureAwait(false);
                BlackBoxRecoveryPath restart = entry.Record!.Analysis!.RecoveryPaths.First(p => p.Steps.Any(s => s.Action?.Tool == "restart_mission"));
                AssertEqual("Not applicable: the mission is Complete.", restart.NotApplicableReason);
                AssertFalse((entry.Record.Analysis.Summary ?? "").Contains("Suggested next step: restart", StringComparison.Ordinal), "the summary no longer recommends a restart");
                AssertContains("Suggested next step: none; not applicable: the mission is Complete.", entry.Record.Analysis.Summary ?? "");
                string brief = await bb.Service.GetBriefAsync(BlackBoxTestKit.Admin(), id).ConfigureAwait(false);
                AssertContains("Not applicable: the mission is Complete.", brief);
                AssertFalse(brief.Contains("Action: `restart_mission", StringComparison.Ordinal), "the brief does not offer the restart action");
            }));

            cases.Add(Case("restart_applicable_while_failed", "While the mission is Failed the restart path applies and the brief offers it", TestTags.Negative, async () =>
            {
                using TestDatabase t = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                using BlackBoxRuntime bb = BlackBoxTestKit.Runtime(t.Driver);
                Mission mission = await BlackBoxTestKit.FailedMissionAsync(t.Driver, null, null, MissionFailureKindEnum.StallRecoveryExhausted, "Captain stalled, recovery exhausted.", MissionStatusEnum.Failed).ConfigureAwait(false);
                string id = (await bb.Capture.RecordMissionFailureAsync(mission, MissionStatusEnum.InProgress, BlackBoxStepEnum.UnconfirmedStop).ConfigureAwait(false))!;
                await bb.Pipeline.ProcessAsync(id).ConfigureAwait(false);

                BlackBoxEntry entry = await bb.Service.GetEntryAsync(BlackBoxTestKit.Admin(), id).ConfigureAwait(false);
                BlackBoxRecoveryPath restart = entry.Record!.Analysis!.RecoveryPaths.First(p => p.Steps.Any(s => s.Action?.Tool == "restart_mission"));
                AssertNull(restart.NotApplicableReason, "a Failed mission can be restarted");
                string brief = await bb.Service.GetBriefAsync(BlackBoxTestKit.Admin(), id).ConfigureAwait(false);
                AssertContains("Action: `restart_mission", brief);
                AssertFalse(brief.Contains("Not applicable:", StringComparison.Ordinal));
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Black Box Auto-Resolution", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<DateTime> CompleteAsync(TestDatabase t, Mission mission, string? commit, string? eventType, string? payload)
        {
            Mission current = (await t.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
            current.Status = MissionStatusEnum.Complete;
            current.CommitHash = commit;
            current.CompletedUtc = DateTime.UtcNow.AddSeconds(1);
            current.FailureReason = null;
            current.FailureKind = null;
            await t.Driver.Missions.UpdateAsync(current).ConfigureAwait(false);
            if (eventType != null) await t.Driver.Events.CreateAsync(new ArmadaEvent(eventType, "Mission completed") { MissionId = mission.Id, EntityType = "mission", EntityId = mission.Id, Payload = payload }).ConfigureAwait(false);
            return (await t.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.CompletedUtc!.Value;
        }

        // A handed-off stage of a voyage whose last stage is Complete, settled the way VoyageSettlement does it.
        private static async Task<Mission> SettledStageAsync(TestDatabase t, Func<Mission, Task>? whileWorkProduced)
        {
            Voyage voyage = await t.Driver.Voyages.CreateAsync(new Voyage("settled")).ConfigureAwait(false);
            Mission stage = await t.Driver.Missions.CreateAsync(new Mission("worker", "w") { VoyageId = voyage.Id, Status = MissionStatusEnum.WorkProduced, CommitHash = "abc1234" }).ConfigureAwait(false);
            await t.Driver.Missions.CreateAsync(new Mission("judge", "j") { VoyageId = voyage.Id, Status = MissionStatusEnum.Complete, DependsOnMissionId = stage.Id }).ConfigureAwait(false);
            if (whileWorkProduced != null) await whileWorkProduced(stage).ConfigureAwait(false);
            List<Mission> missions = await t.Driver.Missions.EnumerateByVoyageAsync(voyage.Id).ConfigureAwait(false);
            AssertEqual(1, await PipelineStageSettler.SettleAsync(t.Driver, missions).ConfigureAwait(false), "the stage is settled");
            return (await t.Driver.Missions.ReadAsync(stage.Id).ConfigureAwait(false))!;
        }

        private static MissionService CreateMissionService(TestDatabase t)
        {
            ArmadaSettings settings = BlackBoxTestKit.Settings();
            StubGitService git = new StubGitService();
            DockService docks = new DockService(BlackBoxTestKit.Logging(), t.Driver, settings, git);
            CaptainService captains = new CaptainService(BlackBoxTestKit.Logging(), t.Driver, settings, git, docks);
            return new MissionService(BlackBoxTestKit.Logging(), t.Driver, settings, docks, captains, git: git);
        }

        private static async Task<string> FailedEntryAsync(TestDatabase t, string missionId, DateTime capturedUtc)
        {
            BlackBoxEntry entry = BlackBoxTestKit.Entry(null, missionId, capturedUtc);
            entry.StatusAfter = "Failed";
            return (await t.Driver.BlackBoxEntries.CreateAsync(entry).ConfigureAwait(false)).Id;
        }

        private static async Task CreateEntriesAsync(TestDatabase t, string missionId, DateTime firstUtc, int count)
        {
            for (int i = 0; i < count; i++) await t.Driver.BlackBoxEntries.CreateAsync(BlackBoxTestKit.Entry(null, missionId, firstUtc.AddSeconds(i))).ConfigureAwait(false);
        }

        private static async Task<List<BlackBoxEntry>> EntriesAsync(TestDatabase t, string missionId)
        {
            return (await t.Driver.BlackBoxEntries.EnumerateByMissionAsync(missionId, null, new EnumerationQuery { MaxResults = 1000 }).ConfigureAwait(false)).Objects;
        }

        private static async Task<long> OpenCountAsync(TestDatabase t, string missionId)
        {
            return await t.Driver.BlackBoxEntries.CountAsync(new BlackBoxEnumerateRequest { MissionId = missionId, Resolution = BlackBoxResolutionEnum.Open }).ConfigureAwait(false);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });
        }

        #endregion

        #region Public-Classes

        /// <summary>
        /// A black box service that runs a hook before each ResolveAsync call and passes every call on. Public because
        /// <see cref="DispatchProxy"/> derives from it.
        /// </summary>
        public class ResolveHookProxy : DispatchProxy
        {
            private IBlackBoxService _Inner = null!;
            private Func<string, Task> _BeforeResolve = null!;

            /// <summary>
            /// Wrap a service.
            /// </summary>
            /// <param name="inner">Service that answers the calls.</param>
            /// <param name="beforeResolve">Runs with the entry id before each resolution; a failure replaces the call.</param>
            /// <returns>The wrapped service.</returns>
            public static IBlackBoxService Create(IBlackBoxService inner, Func<string, Task> beforeResolve)
            {
                IBlackBoxService service = Create<IBlackBoxService, ResolveHookProxy>();
                ResolveHookProxy proxy = (ResolveHookProxy)(object)service;
                proxy._Inner = inner;
                proxy._BeforeResolve = beforeResolve;
                return service;
            }

            /// <inheritdoc />
            protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            {
                if (targetMethod!.Name == nameof(IBlackBoxService.ResolveAsync))
                    return ResolveAsync((AuthContext)args![0]!, (string)args[1]!, (BlackBoxResolveRequest)args[2]!, (CancellationToken)args[3]!);
                return targetMethod.Invoke(_Inner, args);
            }

            private async Task<BlackBoxEntry> ResolveAsync(AuthContext caller, string entryId, BlackBoxResolveRequest request, CancellationToken token)
            {
                await _BeforeResolve(entryId).ConfigureAwait(false);
                return await _Inner.ResolveAsync(caller, entryId, request, token).ConfigureAwait(false);
            }
        }

        #endregion
    }
}
