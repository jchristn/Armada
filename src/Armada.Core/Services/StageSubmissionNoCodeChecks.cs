namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// The checks of a Research report and a Triage decision (AG-6.13), the duties that need no repository. Errors come back
    /// in order so the model can fix them in the same loop.
    /// </summary>
    public static class StageSubmissionNoCodeChecks
    {
        /// <summary>
        /// Check a report.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <param name="errors">Errors to add to.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void CheckReport(StageReportSubmission report, List<string> errors)
        {
            ArgumentNullException.ThrowIfNull(report);
            ArgumentNullException.ThrowIfNull(errors);
            report.Sources ??= new List<StageReportSource>();
            Required(report.Summary, "summary", errors);
            bool hasBody = !String.IsNullOrWhiteSpace(report.Body);
            bool hasArtifact = !String.IsNullOrWhiteSpace(report.BodyArtifactId);
            if (!hasBody && !hasArtifact) errors.Add("body or bodyArtifactId is required: the full report, or the artifact that holds it.");
            if (hasArtifact && !report.BodyArtifactId!.Trim().StartsWith("atf_", StringComparison.Ordinal)) errors.Add("bodyArtifactId must be an artifact id (atf_).");
            if (hasBody && report.Body!.Length > StageReportSubmission.MaxBodyLength)
                errors.Add("body is longer than " + StageReportSubmission.MaxBodyLength + " characters; store it as an artifact and send bodyArtifactId.");
            if (report.Confidence != "high" && report.Confidence != "medium" && report.Confidence != "low")
                errors.Add("confidence must be high, medium or low (exact case); got \"" + report.Confidence + "\".");
            if (report.Sources.Count == 0) errors.Add("sources needs at least one source with a link.");
            for (int i = 0; i < report.Sources.Count; i++)
            {
                StageReportSource source = report.Sources[i];
                string at = "sources[" + i + "]";
                if (source == null) { errors.Add(at + " must be an object."); continue; }
                Required(source.Title, at + ".title", errors);
                if (!IsLink(source.Url)) errors.Add(at + ".url must be an http or https address; got \"" + source.Url + "\".");
            }
        }

        /// <summary>
        /// Check a triage decision.
        /// </summary>
        /// <param name="triage">Decision.</param>
        /// <param name="errors">Errors to add to.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void CheckTriage(StageTriageSubmission triage, List<string> errors)
        {
            ArgumentNullException.ThrowIfNull(triage);
            ArgumentNullException.ThrowIfNull(errors);
            triage.Duplicates ??= new List<StageTriageDuplicate>();
            Required(triage.Classification, "classification", errors);
            Required(triage.Summary, "summary", errors);
            if (triage.Priority != "urgent" && triage.Priority != "high" && triage.Priority != "normal" && triage.Priority != "low")
                errors.Add("priority must be urgent, high, normal or low (exact case); got \"" + triage.Priority + "\".");
            for (int i = 0; i < triage.Duplicates.Count; i++)
            {
                if (triage.Duplicates[i] == null) { errors.Add("duplicates[" + i + "] must be an object."); continue; }
                Required(triage.Duplicates[i].Reference, "duplicates[" + i + "].reference", errors);
            }

            if (triage.Routing == null)
            {
                errors.Add("routing is required.");
                return;
            }

            string decision = triage.Routing.Decision;
            if (decision != StageTriageRouting.Route && decision != StageTriageRouting.Close && decision != StageTriageRouting.Escalate && decision != StageTriageRouting.Defer)
                errors.Add("routing.decision must be route, close, escalate or defer (exact case); got \"" + decision + "\".");
            if (decision == StageTriageRouting.Route) Required(triage.Routing.Target, "routing.target (who receives the item)", errors);
            Required(triage.Routing.Reason, "routing.reason", errors);
        }

        /// <summary>
        /// Whether a text is an absolute http or https address.
        /// </summary>
        /// <param name="url">Text.</param>
        /// <returns>True when it is.</returns>
        public static bool IsLink(string? url)
        {
            return !String.IsNullOrWhiteSpace(url) && Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        private static void Required(string? value, string field, List<string> errors)
        {
            if (String.IsNullOrWhiteSpace(value)) errors.Add(field + " is required.");
        }
    }
}
