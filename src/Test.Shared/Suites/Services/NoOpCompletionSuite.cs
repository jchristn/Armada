namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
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
    /// Descriptors for <see cref="NoOpCompletionDetector"/> and the completion gate that calls it.
    /// Positive cases confirm a fast, empty-diff, trivial-output completion is flagged, and that a quoted,
    /// fenced, or extended completion marker leaves an empty same-commit stage unfinished. Negative cases
    /// confirm real work, slow runs, unknown duration, verbose output, and a standalone completion line are
    /// not flagged. Dock cases run <see cref="MissionService.HandleCompletionAsync"/> against a real git
    /// worktree.
    /// </summary>
    public sealed class NoOpCompletionSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.NoOpCompletion";
        private const string _SecuritySections = "## Findings\nOne, high: src/a.cs:1 takes a path from the request.\n\n## Exploit Paths\nGET /file?p=../secret reads it.\n\n## Recommended Fixes\nCheck the path.\n\n## Residual Risks\nNone.\n\n";
        private const string _OperateSections = "## Commands Run\n```bash\n# push\n./build-all.sh v2.1.0\n```\n\n## Outcome\nPushed shop:v2.1.0.\n\n## Verification\nThe digest and platforms match.\n\n## Residual Risks\nNone.\n\n";
        private const string StaleBranch = "feature/stale";
        private const string SeededBranchDiff = "diff --git a/notes.txt b/notes.txt\n+prior\n";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the no-op completion suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("noop_empty_diff_fast_trivial_is_flagged", "Empty diff + fast + trivial output is flagged", TestTags.Positive, () =>
            {
                AssertTrue(NoOpCompletionDetector.IsNoOp("", "Done.", 1200));
                AssertTrue(NoOpCompletionDetector.IsNoOp(null, "   ", 500));
                AssertTrue(NoOpCompletionDetector.IsNoOp("   \n  ", "[ARMADA:PROGRESS] 100", 3000));
            }));

            cases.Add(Case("noop_nonempty_diff_not_flagged", "Non-empty diff is never flagged", TestTags.Negative, () =>
            {
                AssertFalse(NoOpCompletionDetector.IsNoOp("diff --git a/x b/x\n+change", "Done.", 1000));
            }));

            cases.Add(Case("noop_slow_run_not_flagged", "A slow run is not a fast false-complete", TestTags.Negative, () =>
            {
                // Empty diff but the captain spent real time investigating -> legitimate "nothing to do".
                AssertFalse(NoOpCompletionDetector.IsNoOp("", "Investigated; no change needed.", 120000));
            }));

            cases.Add(Case("noop_unknown_runtime_not_flagged", "Unknown runtime is not flagged (conservative)", TestTags.Negative, () =>
            {
                AssertFalse(NoOpCompletionDetector.IsNoOp("", "Done.", null));
            }));

            cases.Add(Case("noop_verbose_output_not_flagged", "Verbose output is not trivial", TestTags.Negative, () =>
            {
                string verbose = new string('x', 1000);
                AssertFalse(NoOpCompletionDetector.IsNoOp("", verbose, 2000));
            }));

            cases.Add(Case("noop_custom_thresholds_respected", "Custom thresholds are honored", TestTags.Positive, () =>
            {
                // With a 10s cap, a 5s run is fast; with a 2s cap, the same run is not.
                AssertTrue(NoOpCompletionDetector.IsNoOp("", "ok", 5000, maxRuntimeMs: 10000));
                AssertFalse(NoOpCompletionDetector.IsNoOp("", "ok", 5000, maxRuntimeMs: 2000));
            }));

            cases.Add(Case("unfinished_quoted_marker_stays_unfinished", "A quoted completion marker with an empty diff and the same commit is unfinished", TestTags.Positive, () =>
            {
                string commit = "abc111";
                string output = "The notes quote [ARMADA:RESULT] COMPLETE in the middle of a sentence.";
                AssertTrue(
                    NoOpCompletionDetector.IsUnfinishedWork("", output, commit, commit),
                    "quoted marker stays unfinished");
            }));

            cases.Add(Case("unfinished_fenced_marker_stays_unfinished", "A completion marker inside a fence with an empty diff and the same commit is unfinished", TestTags.Positive, () =>
            {
                string commit = "abc111";
                string output = "The reply is below.\n```\n[ARMADA:RESULT] COMPLETE\n```\n";
                AssertTrue(
                    NoOpCompletionDetector.IsUnfinishedWork("", output, commit, commit),
                    "fenced marker stays unfinished");
            }));

            cases.Add(Case("unfinished_marker_with_extra_words_stays_unfinished", "A completion marker with more words on its line and an empty diff on the same commit is unfinished", TestTags.Positive, () =>
            {
                string commit = "abc111";
                string output = "[ARMADA:RESULT] COMPLETE and a summary on the same line";
                AssertTrue(
                    NoOpCompletionDetector.IsUnfinishedWork("", output, commit, commit),
                    "marker with extra words stays unfinished");
            }));

            cases.Add(Case("unfinished_standalone_completion_line_counts", "A standalone completion line with an empty diff and the same commit is finished", TestTags.Negative, () =>
            {
                string commit = "abc111";
                string output = "\n  [ARMADA:RESULT] COMPLETE  \n";
                AssertFalse(
                    NoOpCompletionDetector.IsUnfinishedWork("", output, commit, commit),
                    "standalone completion line counts as finished");
            }));

            cases.Add(CaseAsync("stale_branch_diff_without_dock_changes_is_noop", "A default-branch diff with no files changed since dock start is a no-op", TestTags.Negative, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase()).ConfigureAwait(false);
                AssertContains("notes.txt", stored.DiffSnapshot ?? "");
                AssertEqual(MissionStatusEnum.Failed, stored.Status);
                AssertEqual(MissionFailureKindEnum.NoOp, stored.FailureKind);
                AssertContains("No-op completion", stored.FailureReason ?? "");
            }));

            cases.Add(CaseAsync("stale_branch_diff_without_marker_is_unfinished", "No files since dock start and no completion line is unfinished work", TestTags.Negative, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                {
                    AgentOutput = new string('x', 1000),
                    RuntimeMs = 120000
                }).ConfigureAwait(false);
                AssertContains("notes.txt", stored.DiffSnapshot ?? "");
                AssertEqual(MissionStatusEnum.Failed, stored.Status);
                AssertEqual(MissionFailureKindEnum.NoOp, stored.FailureKind);
                AssertContains("Unfinished completion", stored.FailureReason ?? "");
            }));

            cases.Add(CaseAsync("repeated_noop_tiers up_up_the_ladder", "RS-5.6: once the no-op re-dispatches are spent, the mission tiers up to the next ladder rung with fresh re-dispatches instead of failing", TestTags.Reliability, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { Ladder = true }).ConfigureAwait(false);
                AssertNotEqual(MissionStatusEnum.Failed, stored.Status, "the repeated no-op is not failed while a rung remains");
                AssertEqual(1, stored.TierUpCount);
                AssertEqual("qwen3.8", stored.TieredUpFromModel);
                AssertNotNull(stored.RequestedCaptainId, "pinned to the gpt-6.1 captain");
                AssertEqual(0, stored.NoOpRedispatchAttempts, "the new captain gets its own re-dispatches");
                AssertNull(stored.DiffSnapshot, "the no-op attempt's diff is cleared");
            }));

            cases.Add(CaseAsync("operate_run_without_a_diff_completes", "A fast Operate run that changed no file completes: images were pushed, not files changed", TestTags.Positive, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { EmployeeName = BuiltInEmployeeNames.DevOpsEngineer, CaptureBranchDiff = false, AgentOutput = _OperateSections + NoOpCompletionDetector.CompletionMarker + "\nDone." }).ConfigureAwait(false);
                AssertTrue(String.IsNullOrEmpty(stored.DiffSnapshot), "it changed nothing");
                AssertAccepted(stored);
                AssertEqual(0, stored.NoOpRedispatchAttempts + stored.OutputRepairAttempts + stored.TierUpCount);
            }));

            cases.Add(CaseAsync("operate_run_with_a_commit_completes", "An Operate run that committed a changed operations file completes with that change", TestTags.Positive, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { EmployeeName = BuiltInEmployeeNames.DevOpsEngineer, CommitAfterStart = true, AgentOutput = _OperateSections + NoOpCompletionDetector.CompletionMarker + "\nDone." }).ConfigureAwait(false);
                AssertAccepted(stored);
                AssertContains("added.txt", stored.DiffSnapshot ?? "", "the change goes on to review and landing");
            }));

            cases.Add(CaseAsync("operate_marker_requires_result_sections", "An Operate completion marker does not replace the four required result sections", TestTags.Negative, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                {
                    EmployeeName = BuiltInEmployeeNames.DevOpsEngineer, CaptureBranchDiff = false,
                    AgentOutput = "Pushed.\n" + NoOpCompletionDetector.CompletionMarker + "\nDone."
                }).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Failed, stored.Status, "Commands Run, Outcome, Verification and Residual Risks are required");
                AssertEqual(MissionFailureKindEnum.InvalidOutput, stored.FailureKind);
                AssertEqual(0, stored.OutputRepairAttempts, "rejecting the result must not repeat the operation");
                foreach (string section in new[] { "Commands Run", "Outcome", "Verification", "Residual Risks" })
                    AssertContains(section, stored.FailureReason ?? "", "the reason names what is missing");
                AssertContains("never started again on its own", stored.FailureReason ?? "");
            }));

            cases.Add(CaseAsync("operate_marker_names_the_one_missing_section", "An Operate result as text that lacks one section, or leaves it empty, fails and names that section alone", TestTags.Negative, async () =>
            {
                foreach (string output in new[] { _OperateSections.Replace("## Verification\n", ""), _OperateSections.Replace("The digest and platforms match.\n", "") })
                {
                    Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                    {
                        EmployeeName = BuiltInEmployeeNames.DevOpsEngineer, CaptureBranchDiff = false,
                        AgentOutput = output + NoOpCompletionDetector.CompletionMarker + "\nDone."
                    }).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Failed, stored.Status, output);
                    AssertEqual(MissionFailureKindEnum.InvalidOutput, stored.FailureKind);
                    AssertContains("(with text): Verification.", (stored.FailureReason ?? "") + ".");
                    AssertEqual(0, stored.OutputRepairAttempts);
                }
            }));

            cases.Add(CaseAsync("operate_submission_completes_without_text_sections", "An Operate result handed in through the submit tool completes though the text around it holds no section; a block that the contract refuses does not count", TestTags.Negative, async () =>
            {
                string[] headings = { "Commands Run", "Outcome", "Verification", "Residual Risks" };
                string json = "{\"status\":\"complete\",\"summary\":\"Pushed.\",\"sections\":["
                    + String.Join(",", headings.Select(h => "{\"heading\":\"" + h + "\",\"body\":\"Pushed shop:v2.1.0 and read its digest back.\"}")) + "]}";
                StageSubmissionCheck check = StageSubmissionValidator.Check(StageSubmissionKindEnum.Result, DutyEnum.Operate, json, Constants.DefaultMaxHierarchyDepth);
                AssertTrue(check.Accepted, String.Join("; ", check.Errors));
                string valid = "Submitted." + StageSubmissionText.Block(check.Submission!, "sbm_operate");
                string refused = valid.Replace("\"Verification\"", "\"Notes\"");
                AssertNotEqual(valid, refused, "the block lost a required section");

                Mission accepted = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { EmployeeName = BuiltInEmployeeNames.DevOpsEngineer, CaptureBranchDiff = false, AgentOutput = valid }).ConfigureAwait(false);
                AssertAccepted(accepted);

                Mission failed = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { EmployeeName = BuiltInEmployeeNames.DevOpsEngineer, CaptureBranchDiff = false, AgentOutput = refused }).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Failed, failed.Status);
                AssertEqual(MissionFailureKindEnum.InvalidOutput, failed.FailureKind);
                AssertContains("it lacks the required sections", failed.FailureReason ?? "");
                AssertEqual(0, failed.OutputRepairAttempts, "no repair turn ran the commands again");
            }));

            cases.Add(CaseAsync("security_review_without_a_diff_completes", "A security review that changed no file completes, as an ordinary mission and in Audit mode", TestTags.Positive, async () =>
            {
                foreach (MissionModeEnum mode in new[] { MissionModeEnum.Implementation, MissionModeEnum.Audit })
                {
                    Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                    {
                        EmployeeName = BuiltInEmployeeNames.SecurityEngineer, Duty = DutyEnum.SecurityReview, CaptureBranchDiff = false, Mode = mode,
                        AgentOutput = _SecuritySections + NoOpCompletionDetector.CompletionMarker + "\nDone."
                    }).ConfigureAwait(false);
                    AssertTrue(String.IsNullOrEmpty(stored.DiffSnapshot), mode + " changed nothing");
                    // An Audit mission is finished with its report; nothing of it is left to land.
                    AssertEqual(mode == MissionModeEnum.Audit ? MissionStatusEnum.Complete : MissionStatusEnum.WorkProduced, stored.Status, stored.FailureReason);
                    AssertNull(stored.FailureKind);
                    AssertEqual(0, stored.NoOpRedispatchAttempts + stored.OutputRepairAttempts + stored.TierUpCount, mode.ToString());
                }
            }));

            cases.Add(CaseAsync("security_review_verdict_text_decides_nothing", "A security review that writes a FAIL verdict and an affected case still completes, though the same text from a Judge does not pass", TestTags.Negative, async () =>
            {
                string output = _SecuritySections + "## Affected Case\nFile: src/a.cs:1\nScenario: a path outside the folder is read.\n\n[ARMADA:VERDICT] FAIL\n" + NoOpCompletionDetector.CompletionMarker + "\nDone.";
                Mission review = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { EmployeeName = BuiltInEmployeeNames.SecurityEngineer, Duty = DutyEnum.SecurityReview, CaptureBranchDiff = false, AgentOutput = output }).ConfigureAwait(false);
                AssertAccepted(review);
                AssertEqual(0, review.ReworkRound, "it starts no rework");

                Mission judge = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { EmployeeName = BuiltInEmployeeNames.CodeReviewer, Duty = DutyEnum.Judge, CaptureBranchDiff = false, AgentOutput = output }).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Failed, judge.Status, "the text is a verdict when a Judge writes it");
            }));

            cases.Add(CaseAsync("security_and_document_results_need_their_sections", "A security review or a documentation result as text that lacks a section is not accepted: one repair turn, with the section named", TestTags.Negative, async () =>
            {
                foreach (MissionModeEnum mode in new[] { MissionModeEnum.Implementation, MissionModeEnum.Audit })
                {
                    Mission review = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                    {
                        EmployeeName = BuiltInEmployeeNames.SecurityEngineer, Duty = DutyEnum.SecurityReview, CaptureBranchDiff = false, Mode = mode,
                        AgentOutput = _SecuritySections.Replace("## Exploit Paths\n", "") + NoOpCompletionDetector.CompletionMarker + "\nDone."
                    }).ConfigureAwait(false);
                    AssertNotAcceptedForSection(review, "Exploit Paths");
                }

                Mission written = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                {
                    EmployeeName = BuiltInEmployeeNames.TechnicalWriter, Duty = DutyEnum.Document, CommitAfterStart = true,
                    AgentOutput = "## Documents Changed\nadded.txt\n\n## Accuracy Checks\nRan the command.\n\n" + NoOpCompletionDetector.CompletionMarker + "\nDone."
                }).ConfigureAwait(false);
                AssertNotAcceptedForSection(written, "Residual Gaps");
            }));

            cases.Add(CaseAsync("document_run_with_a_commit_completes", "A documentation stage completes with its commit like Build work, and a Record stage of the same employee still needs neither a diff, a section nor a completion line", TestTags.Positive, async () =>
            {
                string sections = "## Documents Changed\nadded.txt\n\n## Accuracy Checks\nRan the command.\n\n## Residual Gaps\nNone.\n\n" + NoOpCompletionDetector.CompletionMarker + "\nDone.";
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { EmployeeName = BuiltInEmployeeNames.TechnicalWriter, Duty = DutyEnum.Document, CommitAfterStart = true, AgentOutput = sections }).ConfigureAwait(false);
                AssertAccepted(stored);
                AssertContains("added.txt", stored.DiffSnapshot ?? "", "the change goes on to review and landing");

                Mission record = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { EmployeeName = BuiltInEmployeeNames.TechnicalWriter, Duty = DutyEnum.Record, CaptureBranchDiff = false, AgentOutput = "Recorded two memories." }).ConfigureAwait(false);
                AssertAccepted(record);
            }));

            cases.Add(CaseAsync("build_marker_needs_no_operate_sections", "The section check holds only for work that runs once: a Build stage completes with its marker", TestTags.Positive, async () =>
            {
                AssertAccepted(await CompleteStaleBranchAsync(new NoOpStaleBranchCase { CommitAfterStart = true }).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("operate_run_without_its_completion_line_waits_for_a_person", "An Operate run that never said it finished fails and is not run again: it may have stopped between two commands", TestTags.Negative, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { EmployeeName = BuiltInEmployeeNames.DevOpsEngineer, CaptureBranchDiff = false, AgentOutput = "Pushing the first image now." }).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Failed, stored.Status);
                AssertEqual(MissionFailureKindEnum.InvalidOutput, stored.FailureKind);
                AssertContains("without its completion line", stored.FailureReason ?? "");
                AssertContains("never started again on its own", stored.FailureReason ?? "");
                AssertEqual(0, stored.OutputRepairAttempts, "no repair turn ran the commands again");
            }));

            cases.Add(CaseAsync("new_commit_since_dock_start_is_not_noop", "A commit after dock start is not a no-op", TestTags.Positive, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { CommitAfterStart = true }).ConfigureAwait(false);
                AssertAccepted(stored);
            }));

            cases.Add(CaseAsync("tracked_edit_since_dock_start_is_not_noop", "A tracked edit after dock start is not a no-op", TestTags.Positive, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { EditAfterStart = true }).ConfigureAwait(false);
                AssertAccepted(stored);
            }));

            cases.Add(CaseAsync("untracked_file_since_dock_start_is_not_noop", "An untracked file after dock start is not a no-op", TestTags.Positive, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { UntrackedAfterStart = true }).ConfigureAwait(false);
                AssertAccepted(stored);
            }));

            cases.Add(CaseAsync("slow_completion_without_dock_changes_is_not_noop", "A slow completion with no new files keeps the runtime exemption", TestTags.Negative, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { RuntimeMs = 120000 }).ConfigureAwait(false);
                AssertContains("notes.txt", stored.DiffSnapshot ?? "");
                AssertAccepted(stored);
            }));

            cases.Add(CaseAsync("missing_dock_start_with_branch_diff_is_not_rejected", "A missing dock start commit falls back to the stored branch diff", TestTags.Negative, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { RecordStart = false }).ConfigureAwait(false);
                AssertContains("notes.txt", stored.DiffSnapshot ?? "");
                AssertAccepted(stored);
            }));

            cases.Add(CaseAsync("missing_dock_start_without_diff_falls_back_to_stored_diff", "A missing dock start commit judges the empty stored diff, so the check still runs", TestTags.Negative, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                {
                    RecordStart = false,
                    CaptureBranchDiff = false
                }).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Failed, stored.Status);
                AssertEqual(MissionFailureKindEnum.NoOp, stored.FailureKind);
                AssertContains("No-op completion", stored.FailureReason ?? "");
            }));

            cases.Add(CaseAsync("missing_dock_start_with_new_files_falls_back_to_stored_diff", "A missing dock start commit still accepts a stored diff that holds new work", TestTags.Positive, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                {
                    RecordStart = false,
                    CommitAfterStart = true
                }).ConfigureAwait(false);
                AssertContains("added.txt", stored.DiffSnapshot ?? "");
                AssertAccepted(stored);
            }));

            cases.Add(CaseAsync("removed_worktree_with_branch_diff_is_not_rejected", "A Git error falls back to the stored branch diff", TestTags.Negative, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                {
                    RemoveWorktree = true,
                    CaptureBranchDiff = false,
                    SeededDiff = SeededBranchDiff
                }).ConfigureAwait(false);
                AssertContains("notes.txt", stored.DiffSnapshot ?? "");
                AssertAccepted(stored);
            }));

            cases.Add(CaseAsync("removed_worktree_without_diff_falls_back_to_stored_diff", "A Git error falls back to the empty stored diff instead of skipping the check", TestTags.Negative, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                {
                    RemoveWorktree = true,
                    CaptureBranchDiff = false
                }).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Failed, stored.Status);
                AssertEqual(MissionFailureKindEnum.NoOp, stored.FailureKind);
                AssertContains("No-op completion", stored.FailureReason ?? "");
            }));

            cases.Add(CaseAsync("audit_without_dock_changes_completes", "An Audit mission with no new files still completes", TestTags.Positive, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase { Mode = MissionModeEnum.Audit }).ConfigureAwait(false);
                AssertContains("notes.txt", stored.DiffSnapshot ?? "");
                AssertEqual(MissionStatusEnum.Complete, stored.Status);
                AssertNull(stored.FailureKind);
                AssertEqual(0, stored.NoOpRedispatchAttempts);
            }));

            cases.Add(CaseAsync("review_stage_with_short_verdict_is_not_a_no_op", "A Judge stage with a short verdict and no changes is not failed or re-dispatched as a no-op (row no_op_not_a_work_stage)", TestTags.Negative, async () =>
            {
                Mission stored = await CompleteStaleBranchAsync(new NoOpStaleBranchCase
                {
                    EmployeeName = LegacyPersonaDuties.Judge,
                    AgentOutput = StageOutputContract.VerdictMarker + " PASS"
                }).ConfigureAwait(false);
                AssertTrue(stored.FailureKind != MissionFailureKindEnum.NoOp, "a Judge stage was failed as a no-op: " + stored.FailureReason);
                // It goes on to its output contract (here a repair, because the verdict lacks its lens sections), not to the no-op gate.
                AssertEqual(0, stored.NoOpRedispatchAttempts);
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "No-Op Completion Detector",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static void AssertAccepted(Mission mission)
        {
            AssertEqual(MissionStatusEnum.WorkProduced, mission.Status);
            AssertNull(mission.FailureKind);
            AssertEqual(0, mission.NoOpRedispatchAttempts);
        }

        // The stage goes back for its one repair turn, or fails; either way the section is named and nothing is accepted.
        private static void AssertNotAcceptedForSection(Mission stored, string section)
        {
            AssertFalse(stored.Status == MissionStatusEnum.WorkProduced || stored.Status == MissionStatusEnum.Complete, stored.Status.ToString());
            AssertEqual(1, stored.OutputRepairAttempts, "one repair turn: " + stored.Status + " " + stored.FailureReason);
            AssertContains(section, (stored.FailureReason ?? "") + (MissionNotes.Get(stored, MissionNoteKindEnum.OutputRepair) ?? ""), "the section is named");
        }

        private static async Task<Mission> CompleteStaleBranchAsync(NoOpStaleBranchCase scenario)
        {
            string root = TestTemp.NewDirectory("noop-completion");
            string repo = TestGitRepoHelper.CreateWorkingRepoCopy();
            try
            {
                await RunGitAsync(repo, "checkout", "-q", "-b", StaleBranch).ConfigureAwait(false);
                await File.WriteAllTextAsync(Path.Combine(repo, "notes.txt"), "prior\n").ConfigureAwait(false);
                await RunGitAsync(repo, "add", "notes.txt").ConfigureAwait(false);
                await RunGitAsync(repo, "commit", "-q", "-m", "prior work").ConfigureAwait(false);
                string start = (await RunGitAsync(repo, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();

                if (scenario.CommitAfterStart)
                {
                    await File.WriteAllTextAsync(Path.Combine(repo, "added.txt"), "added\n").ConfigureAwait(false);
                    await RunGitAsync(repo, "add", "added.txt").ConfigureAwait(false);
                    await RunGitAsync(repo, "commit", "-q", "-m", "new work").ConfigureAwait(false);
                }

                if (scenario.EditAfterStart)
                {
                    await File.WriteAllTextAsync(Path.Combine(repo, "notes.txt"), "edited\n").ConfigureAwait(false);
                }

                if (scenario.UntrackedAfterStart)
                {
                    await File.WriteAllTextAsync(Path.Combine(repo, "extra.txt"), "extra\n").ConfigureAwait(false);
                }

                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    DatabaseDriver db = testDb.Driver;
                    LoggingModule logging = LocalLogging.Create();
                    ArmadaSettings settings = new ArmadaSettings();
                    settings.LogDirectory = Path.Combine(root, "logs");
                    settings.DocksDirectory = Path.Combine(root, "docks");
                    settings.ReposDirectory = Path.Combine(root, "repos");
                    settings.MaxNoOpRedispatchAttempts = 0;
                    Directory.CreateDirectory(settings.LogDirectory);
                    Directory.CreateDirectory(settings.DocksDirectory);
                    Directory.CreateDirectory(settings.ReposDirectory);

                    GitService git = new GitService(logging);
                    DockService docks = new DockService(logging, db, settings, git);
                    CaptainService captains = new CaptainService(logging, db, settings, git, docks);
                    MissionService missions = new MissionService(logging, db, settings, docks, captains, git: git);
                    if (scenario.CaptureBranchDiff)
                    {
                        missions.OnCaptureDiff = async (mission, dock) =>
                        {
                            string diff = await git.DiffAsync(dock.WorktreePath!, "main").ConfigureAwait(false);
                            mission.DiffSnapshot = diff;
                            await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
                        };
                    }

                    Fleet fleet = new Fleet("Example");
                    await db.Fleets.CreateAsync(fleet).ConfigureAwait(false);
                    Vessel vessel = new Vessel("Example", "https://example.invalid/repo.git");
                    vessel.FleetId = fleet.Id;
                    vessel.DefaultBranch = "main";
                    await db.Vessels.CreateAsync(vessel).ConfigureAwait(false);

                    Captain captain = new Captain("captain");
                    captain.State = CaptainStateEnum.Working;
                    if (scenario.Ladder)
                    {
                        captain.Model = "qwen3.8";
                        Employee worker = new Employee(LegacyPersonaDuties.Worker, "employee.worker");
                        worker.Ladder = new List<EmployeeCaptainPriority> { new EmployeeCaptainPriority { Model = "qwen3.8" }, new EmployeeCaptainPriority { Model = "gpt-6.1" } };
                        await db.Employees.CreateAsync(worker).ConfigureAwait(false);
                        await db.Captains.CreateAsync(new Captain("gpt") { Model = "gpt-6.1", State = CaptainStateEnum.Idle }).ConfigureAwait(false);
                    }
                    await db.Captains.CreateAsync(captain).ConfigureAwait(false);

                    Dock dock = new Dock(vessel.Id);
                    dock.CaptainId = captain.Id;
                    dock.BranchName = StaleBranch;
                    dock.WorktreePath = repo;
                    dock.Active = true;
                    await db.Docks.CreateAsync(dock).ConfigureAwait(false);

                    if (scenario.RecordStart)
                    {
                        string startDirectory = Path.Combine(settings.LogDirectory, "docks");
                        Directory.CreateDirectory(startDirectory);
                        await File.WriteAllTextAsync(Path.Combine(startDirectory, dock.Id + ".start"), start + "\n").ConfigureAwait(false);
                    }

                    if (scenario.RemoveWorktree)
                    {
                        TestTemp.TryDelete(repo);
                    }

                    Mission mission = new Mission("Example");
                    mission.Status = MissionStatusEnum.InProgress;
                    mission.Mode = scenario.Mode;
                    mission.EmployeeName = scenario.EmployeeName;
                    mission.Duty = scenario.Duty ?? DutyResolver.OfName(scenario.EmployeeName);
                    mission.VesselId = vessel.Id;
                    mission.CaptainId = captain.Id;
                    mission.DockId = dock.Id;
                    mission.BranchName = StaleBranch;
                    mission.CommitHash = start;
                    mission.TotalRuntimeMs = scenario.RuntimeMs;
                    mission.AgentOutput = scenario.AgentOutput;
                    mission.DiffSnapshot = scenario.SeededDiff;
                    await db.Missions.CreateAsync(mission).ConfigureAwait(false);
                    captain.Assignment = mission;
                    await CaptainAssignmentFixture.UpdateAsync(db, captain).ConfigureAwait(false);

                    await missions.HandleCompletionAsync(captain, mission.Id).ConfigureAwait(false);
                    Mission? stored = await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                    AssertNotNull(stored);
                    return stored!;
                }
            }
            finally
            {
                TestTemp.TryDelete(repo);
                TestTemp.TryDelete(root);
            }
        }

        private static async Task<string> RunGitAsync(string workingDirectory, params string[] args)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "git",
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            startInfo.Environment["LC_ALL"] = "C";
            startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";
            startInfo.Environment["GCM_INTERACTIVE"] = "Never";

            foreach (string arg in args)
            {
                startInfo.ArgumentList.Add(arg);
            }

            using (Process process = new Process { StartInfo = startInfo })
            {
                process.Start();
                string stdout = await process.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
                string stderr = await process.StandardError.ReadToEndAsync().ConfigureAwait(false);
                await process.WaitForExitAsync().ConfigureAwait(false);
                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException("git failed (exit " + process.ExitCode + "): " + stderr.Trim());
                }

                return stdout;
            }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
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
    }
}
