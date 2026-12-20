namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;
    using Armada.Tui.Services;

    /// <summary>
    /// Reports and briefs in the words a person uses, and as a text to read from top to bottom. Thread-safe: no state.
    /// </summary>
    public static class ReportText
    {
        #region Public-Methods

        /// <summary>
        /// What kind of report it is.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>English label.</returns>
        public static string Kind(ReportKindEnum kind)
        {
            switch (kind)
            {
                case ReportKindEnum.Status: return "Status report";
                case ReportKindEnum.Incident: return "Incident report";
                case ReportKindEnum.Decision: return "Decision report";
                case ReportKindEnum.Handoff: return "Handoff report";
                case ReportKindEnum.Brief: return "Brief";
                default: return kind.ToString();
            }
        }

        /// <summary>
        /// How things are, as the writer sees them.
        /// </summary>
        /// <param name="health">Health.</param>
        /// <returns>English label.</returns>
        public static string Health(ReportHealthEnum health)
        {
            switch (health)
            {
                case ReportHealthEnum.Healthy: return "Healthy";
                case ReportHealthEnum.AtRisk: return "At risk";
                case ReportHealthEnum.Unhealthy: return "Unhealthy";
                default: return "Health not known";
            }
        }

        /// <summary>
        /// A reason the Admiral gives for the health of an employee, in the person's language. An unknown one stays as written.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="reason">Reason in English.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string HealthReason(ITextLocalizer loc, string reason)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(reason);
            Match report = Regex.Match(reason, @"^Its latest report \(\S+\) says (\w+)\.$", RegexOptions.CultureInvariant);
            if (report.Success) return loc.T("Its latest report says: {{health}}.", LocalizationArgs.Of("health", Enum.TryParse(report.Groups[1].Value, out ReportHealthEnum health) ? loc.T(Health(health)) : report.Groups[1].Value));
            Match wake = Regex.Match(reason, @"^Its last wake ended (\w+)\.$", RegexOptions.CultureInvariant);
            if (wake.Success) return loc.T("Its last wake ended: {{outcome}}.", LocalizationArgs.Of("outcome", loc.T(InsightWords.Part("by_outcome", wake.Groups[1].Value))));
            Match waiting = Regex.Match(reason, @"^(\d+) escalations? waits? for it\.$", RegexOptions.CultureInvariant);
            if (waiting.Success) return loc.T("{count, plural, one {# problem was passed up to it.} other {# problems were passed up to it.}}", LocalizationArgs.Of("count", Int32.Parse(waiting.Groups[1].Value, CultureInfo.InvariantCulture)));
            Match below = Regex.Match(reason, @"^(\d+) employees? below it reports? Unhealthy\.$", RegexOptions.CultureInvariant);
            if (below.Success) return loc.T("{count, plural, one {# employee below it is unhealthy.} other {# employees below it are unhealthy.}}", LocalizationArgs.Of("count", Int32.Parse(below.Groups[1].Value, CultureInfo.InvariantCulture)));
            return loc.T(reason);
        }

        /// <summary>
        /// Theme status of a health.
        /// </summary>
        /// <param name="health">Health.</param>
        /// <returns>Status name, empty when it is not known.</returns>
        public static string Status(ReportHealthEnum health)
        {
            return health == ReportHealthEnum.Healthy ? "Healthy" : health == ReportHealthEnum.AtRisk ? "Warning" : health == ReportHealthEnum.Unhealthy ? "Unhealthy" : "";
        }

        /// <summary>
        /// Who a report is for.
        /// </summary>
        /// <param name="audience">Audience.</param>
        /// <returns>English label.</returns>
        public static string Audience(ReportAudienceEnum audience)
        {
            return audience == ReportAudienceEnum.Owner ? "The person it answers to" : audience == ReportAudienceEnum.Chain ? "Every manager above it" : "Its manager";
        }

        /// <summary>
        /// The label of a figure. The four a brief opens with are Armada's own and are translated; the others are the
        /// writer's words.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="metric">Figure.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Label(ITextLocalizer loc, ReportMetric metric)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(metric);
            if (!metric.Counted) return String.IsNullOrEmpty(metric.Label) ? metric.Name : metric.Label;
            switch (metric.Name)
            {
                case "acts_without_asking": return loc.T("Done without asking you");
                case "waiting_decision": return loc.T("Decisions that wait for you");
                case "waiting_problem": return loc.T("Problems that wait for you");
                case "waiting_notice": return loc.T("Notices that wait for you");
                default: return metric.Label;
            }
        }

        /// <summary>
        /// The value of a figure with its unit.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="metric">Figure.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Value(ITextLocalizer loc, ReportMetric metric)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(metric);
            string number = metric.Value == Math.Floor(metric.Value) && Math.Abs(metric.Value) < 1e15 ? loc.FormatNumber((long)metric.Value) : metric.Value.ToString("0.##", CultureInfo.InvariantCulture);
            return String.IsNullOrEmpty(metric.Unit) ? number : metric.Unit == "%" ? number + "%" : number + " " + metric.Unit;
        }

        /// <summary>
        /// A report to read from top to bottom: its figures in short, its text, what is wrong and what to decide.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="report">Report.</param>
        /// <returns>Markdown.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Markdown(ITextLocalizer loc, Report report)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(report);
            StringBuilder text = new StringBuilder();
            foreach (ReportMetric metric in report.Metrics.Where(m => m.Counted)) text.Append("- ").Append(Label(loc, metric)).Append(": **").Append(Value(loc, metric)).Append("**\n");
            if (text.Length > 0) text.Append('\n');
            text.Append(String.IsNullOrWhiteSpace(report.Body) ? loc.T("It has no text beyond its title.") : report.Body.Trim()).Append("\n\n");
            List(text, loc.T("What is wrong"), report.Issues);
            List(text, loc.T("What needs a decision"), report.Decisions);
            return text.ToString().TrimEnd();
        }

        #endregion

        #region Private-Methods

        private static void List(StringBuilder text, string heading, List<string> entries)
        {
            if (entries.Count == 0) return;
            text.Append("## ").Append(heading).Append("\n\n");
            foreach (string entry in entries) text.Append("- ").Append(entry.Trim().Replace("\r", "").Replace("\n", "\n  ")).Append('\n');
            text.Append('\n');
        }

        #endregion
    }
}
