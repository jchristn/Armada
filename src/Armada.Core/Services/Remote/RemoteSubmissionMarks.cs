namespace Armada.Core.Services.Remote
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Core.Models;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// Marks the structured result of a remote employee as untrusted (AG-11.1, O-23): every free text in it is wrapped like the
    /// prose that came with it, so a finding, a verdict's reasons or the slices of a plan reach the next prompt marked. What a
    /// contract fixes (a verdict, a priority, an id, a path, a version, an address) keeps its form. A slice's title names a
    /// mission in lists, so it has no mark: it is cleaned and cut to <see cref="MaxTitleLength"/>.
    /// </summary>
    public static class RemoteSubmissionMarks
    {
        /// <summary>
        /// Characters kept of a slice's title.
        /// </summary>
        public const int MaxTitleLength = 120;

        // Room for the two marks, so a body at its limit still meets the contract when it is read again.
        private const int _MarkLength = 300;

        /// <summary>
        /// Mark a submission that has passed its contract.
        /// </summary>
        /// <param name="submission">The submission. It is changed in place.</param>
        /// <param name="handle">The remote employee's handle or name, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when submission is null.</exception>
        public static void Apply(StageSubmissionEnvelope submission, string? handle)
        {
            ArgumentNullException.ThrowIfNull(submission);
            if (submission.Plan != null) MarkPlan(submission.Plan, handle);
            if (submission.Verdict != null) MarkVerdict(submission.Verdict, handle);
            if (submission.Result != null) MarkResult(submission.Result, handle);
            if (submission.Report != null) MarkReport(submission.Report, handle);
            if (submission.Triage != null) MarkTriage(submission.Triage, handle);
            if (submission.Release != null) MarkRelease(submission.Release, handle);
        }

        private static void MarkPlan(ArchitectPlan plan, string? handle)
        {
            plan.Decisions = Lines(plan.Decisions, handle);
            for (int i = 0; i < plan.Missions.Count; i++)
            {
                ArchitectPlanMission mission = plan.Missions[i];
                mission.Title = Title(mission.Title, i + 1);
                mission.Description = Text(mission.Description, handle);
                mission.ValidationCommands = Lines(mission.ValidationCommands, handle);
                foreach (ArchitectAcceptanceCriterion criterion in mission.AcceptanceCriteria ?? new List<ArchitectAcceptanceCriterion>())
                {
                    criterion.Scenario = Line(criterion.Scenario, handle);
                    criterion.Expected = Line(criterion.Expected, handle);
                    criterion.Verification = Line(criterion.Verification, handle);
                    criterion.NegativeCases = Lines(criterion.NegativeCases, handle);
                    criterion.NegativeCasesNotApplicableReason = Line(criterion.NegativeCasesNotApplicableReason, handle);
                }
            }
        }

        private static void MarkVerdict(StageVerdictSubmission verdict, string? handle)
        {
            verdict.Correctness = Text(verdict.Correctness, handle)!;
            verdict.BlastRadius = Text(verdict.BlastRadius, handle)!;
            verdict.SourceFidelity = Text(verdict.SourceFidelity, handle)!;
            verdict.Summary = Text(verdict.Summary, handle);
            verdict.SpecConflict = Text(verdict.SpecConflict, handle);
            MarkFindings(verdict.Findings, handle);
            MarkVerifications(verdict.Verifications, handle);
            MarkEvidence(verdict.Evidence, handle);
        }

        private static void MarkResult(StageResultSubmission result, string? handle)
        {
            result.Summary = Text(result.Summary, handle)!;
            foreach (StageReportSection section in result.Sections ?? new List<StageReportSection>()) section.Body = Text(section.Body, handle)!;
            MarkFindings(result.Findings, handle);
            foreach (StageDisposition disposition in result.Dispositions ?? new List<StageDisposition>()) disposition.Reason = Line(disposition.Reason, handle);
            MarkVerifications(result.Verifications, handle);
            MarkEvidence(result.Evidence, handle);
        }

        private static void MarkReport(StageReportSubmission report, string? handle)
        {
            report.Summary = Text(report.Summary, handle)!;
            int room = StageReportSubmission.MaxBodyLength - _MarkLength;
            report.Body = Text(report.Body != null && report.Body.Length > room ? report.Body.Substring(0, room) : report.Body, handle);
            report.ConfidenceReason = Text(report.ConfidenceReason, handle);
            foreach (StageReportSource source in report.Sources)
            {
                source.Title = Line(source.Title, handle)!;
                source.Note = Line(source.Note, handle);
            }
        }

        private static void MarkTriage(StageTriageSubmission triage, string? handle)
        {
            triage.Summary = Text(triage.Summary, handle)!;
            triage.Classification = Line(triage.Classification, handle)!;
            triage.Routing.Reason = Text(triage.Routing.Reason, handle)!;
            foreach (StageTriageDuplicate duplicate in triage.Duplicates) duplicate.Note = Line(duplicate.Note, handle);
        }

        private static void MarkRelease(StageReleaseSubmission release, string? handle)
        {
            release.Summary = Text(release.Summary, handle)!;
            release.VersionReason = Text(release.VersionReason, handle);
            release.Notes = Text(release.Notes, handle);
            release.Evidence = Lines(release.Evidence, handle);
        }

        private static void MarkFindings(List<StageFinding>? findings, string? handle)
        {
            foreach (StageFinding finding in findings ?? new List<StageFinding>())
            {
                finding.Scenario = Line(finding.Scenario, handle)!;
                finding.RequiredFix = Line(finding.RequiredFix, handle);
            }
        }

        private static void MarkVerifications(List<StageVerification>? verifications, string? handle)
        {
            foreach (StageVerification verification in verifications ?? new List<StageVerification>()) verification.Evidence = Line(verification.Evidence, handle)!;
        }

        private static void MarkEvidence(StageEvidence? evidence, string? handle)
        {
            if (evidence != null) evidence.ChecksRun = Lines(evidence.ChecksRun, handle);
        }

        private static string? Text(string? text, string? handle)
        {
            return String.IsNullOrWhiteSpace(text) ? text : RemoteResultText.Wrap(text, handle);
        }

        private static string? Line(string? text, string? handle)
        {
            return String.IsNullOrWhiteSpace(text) ? text : RemoteResultText.WrapInline(text, handle);
        }

        private static List<string> Lines(List<string>? texts, string? handle)
        {
            return (texts ?? new List<string>()).Select(t => Line(t, handle) ?? "").ToList();
        }

        // Cut titles get their number, so two that were alike at the start stay two.
        private static string? Title(string? title, int number)
        {
            string clean = Regex.Replace(UntrustedContent.Unwrap(RemoteResultText.WrapInline(title, null)) ?? "", @"\s+", " ").Trim();
            return clean.Length <= MaxTitleLength ? clean : clean.Substring(0, MaxTitleLength - 10).TrimEnd() + "... (" + number + ")";
        }
    }
}
