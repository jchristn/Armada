namespace Armada.Core.Services
{
    using System;
    using System.Linq;
    using System.Text;
    using Armada.Core.Models;

    /// <summary>
    /// The canonical text of a Research report and a Triage decision (AG-6.13), ending with the completion line so that a
    /// stage of either duty finishes as any result does.
    /// </summary>
    public static class StageSubmissionNoCodeText
    {
        /// <summary>
        /// Render a report.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <param name="text">Builder.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void RenderReport(StageReportSubmission report, StringBuilder text)
        {
            ArgumentNullException.ThrowIfNull(report);
            ArgumentNullException.ThrowIfNull(text);
            text.Append("## Summary\n").Append(report.Summary.Trim()).Append("\n\n");
            if (!String.IsNullOrWhiteSpace(report.Body)) text.Append("## Report\n").Append(report.Body!.Trim()).Append("\n\n");
            if (!String.IsNullOrWhiteSpace(report.BodyArtifactId)) text.Append("## Report\nIn artifact ").Append(report.BodyArtifactId!.Trim()).Append(".\n\n");
            text.Append("## Sources\n");
            int number = 1;
            foreach (StageReportSource source in report.Sources)
            {
                text.Append(number++).Append(". ").Append(source.Title.Trim()).Append(": ").Append(source.Url.Trim());
                if (!String.IsNullOrWhiteSpace(source.Note)) text.Append(" (").Append(source.Note!.Trim()).Append(')');
                text.Append('\n');
            }

            text.Append("\n## Confidence\n").Append(report.Confidence);
            if (!String.IsNullOrWhiteSpace(report.ConfidenceReason)) text.Append(": ").Append(report.ConfidenceReason!.Trim());
            text.Append("\n\n");
            text.Append(StageOutputContract.ResultCompleteLine).Append('\n');
            text.Append(report.Summary.Trim()).Append('\n');
        }

        /// <summary>
        /// Render a triage decision.
        /// </summary>
        /// <param name="triage">Decision.</param>
        /// <param name="text">Builder.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void RenderTriage(StageTriageSubmission triage, StringBuilder text)
        {
            ArgumentNullException.ThrowIfNull(triage);
            ArgumentNullException.ThrowIfNull(text);
            text.Append("## Classification\n").Append(triage.Classification.Trim()).Append("\n\n");
            text.Append("## Priority\n").Append(triage.Priority).Append("\n\n");
            if (triage.Duplicates.Count > 0)
            {
                text.Append("## Duplicates\n");
                foreach (StageTriageDuplicate duplicate in triage.Duplicates)
                {
                    text.Append("- ").Append(duplicate.Reference.Trim());
                    if (!String.IsNullOrWhiteSpace(duplicate.Note)) text.Append(": ").Append(duplicate.Note!.Trim());
                    text.Append('\n');
                }

                text.Append('\n');
            }

            text.Append("## Routing\n").Append(triage.Routing.Decision);
            if (!String.IsNullOrWhiteSpace(triage.Routing.Target)) text.Append(" to ").Append(triage.Routing.Target!.Trim());
            text.Append(": ").Append(triage.Routing.Reason.Trim()).Append("\n\n");
            text.Append(StageOutputContract.ResultCompleteLine).Append('\n');
            text.Append(triage.Summary.Trim()).Append('\n');
        }

        /// <summary>
        /// Render a release.
        /// </summary>
        /// <param name="release">Release.</param>
        /// <param name="text">Builder.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void RenderRelease(StageReleaseSubmission release, StringBuilder text)
        {
            ArgumentNullException.ThrowIfNull(release);
            ArgumentNullException.ThrowIfNull(text);
            text.Append("## Version\n").Append(release.Version.Trim());
            if (!String.IsNullOrWhiteSpace(release.VersionReason)) text.Append(": ").Append(release.VersionReason!.Trim());
            text.Append("\n\n");
            if (release.Artifacts.Count > 0)
            {
                text.Append("## Artifacts\n");
                foreach (StageReleaseArtifact artifact in release.Artifacts)
                {
                    text.Append("- ").Append(artifact.FileName.Trim()).Append(" sha256:").Append(artifact.Sha256.Trim());
                    if (!String.IsNullOrWhiteSpace(artifact.Registry)) text.Append(" to ").Append(artifact.Registry!.Trim());
                    if (!String.IsNullOrWhiteSpace(artifact.Url)) text.Append(" (").Append(artifact.Url!.Trim()).Append(')');
                    text.Append('\n');
                }

                text.Append('\n');
            }

            if (!String.IsNullOrWhiteSpace(release.Tag)) text.Append("## Tag\n").Append(release.Tag!.Trim()).Append("\n\n");
            if (!String.IsNullOrWhiteSpace(release.Notes)) text.Append("## Notes\n").Append(release.Notes!.Trim()).Append("\n\n");
            text.Append("## Evidence\n");
            foreach (string evidence in release.Evidence) text.Append("- ").Append(evidence.Trim()).Append('\n');
            text.Append('\n').Append(StageOutputContract.ResultCompleteLine).Append('\n');
            text.Append(release.Summary.Trim()).Append('\n');
        }
    }
}
