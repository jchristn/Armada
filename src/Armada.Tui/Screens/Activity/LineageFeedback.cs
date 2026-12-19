namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Feedback;
    using Armada.Tui.Screens.Guards;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What the page of a lineage says about its limits and its reviews: why it is held, how much of each limit is used, what
    /// reviewers found and what was done about it, and what the work took. UI-thread only.
    /// </summary>
    public static class LineageFeedback
    {
        #region Public-Members

        /// <summary>
        /// The most findings the page lists; the rest are in Feedback.
        /// </summary>
        public const int MaxFindings = 20;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Why the lineage is held, in a sentence for somebody who never read the guard table, and what to do about it.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="view">Detail view.</param>
        /// <param name="detail">Lineage.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Hold(TuiContext context, LinkDetailView view, LineageDetail detail)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(view);
            ArgumentNullException.ThrowIfNull(detail);
            if (detail.Hold == null) return;
            GuardEvent? trip = detail.GuardEvents.FirstOrDefault(g => g.FreezeId != null && g.FreezeId == detail.Hold.FreezeId);
            if (trip == null)
            {
                view.Row("Frozen", EntityUi.Dash(detail.Hold.Reason), t => t.Warning);
                return;
            }

            view.Row("Frozen", GuardText.Trip(context.Loc, trip.Guard, trip.Used, trip.Limit), t => t.Warning);
            view.Row("Why", context.Loc.T(GuardText.Help(trip.Guard)));
            view.Link("What now", context.Loc.T("Let it go on, raise the limit, or end it, in Needs You."), () => context.Navigate("/inbox?item=" + Uri.EscapeDataString(trip.FreezeId!)));
        }

        /// <summary>
        /// The counters of the lineage, such as "Hop 5 of 8".
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="view">Detail view.</param>
        /// <param name="guards">Guards in force for the lineage, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when the context or the view is null.</exception>
        public static void Counters(TuiContext context, LinkDetailView view, GuardsInForce? guards)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(view);
            string label = "Limits";
            foreach (LineageCounter counter in GuardText.Counters(context.Loc, guards))
            {
                view.Row(label, counter.WithBar(), t => counter.Reached ? t.Error : counter.Near ? t.Warning : t.Text);
                label = "";
            }
        }

        /// <summary>
        /// What reviewers found, what was done about each, and who decided the disputed ones.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="view">Detail view.</param>
        /// <param name="lineageId">Lineage id.</param>
        /// <param name="findings">The first findings, or null when they could not be read.</param>
        /// <exception cref="ArgumentNullException">Thrown when the context or the view is null.</exception>
        public static void Findings(TuiContext context, LinkDetailView view, string lineageId, EnumerationResult<Finding>? findings)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(view);
            if (findings == null) return;
            view.Section("What reviewers found");
            if (findings.Objects.Count == 0) view.Row("", context.Loc.T("Nothing."), t => t.Muted);
            foreach (Finding finding in findings.Objects)
            {
                string id = finding.Id;
                bool disputed = finding.State == FindingStateEnum.Disputed || finding.DisputeUpheld.HasValue;
                string outcome = disputed && finding.DisputeUpheld.HasValue ? finding.DisputeUpheld.Value ? "The finding stands" : "The finding is dropped"
                    : finding.Disposition == null || finding.State == FindingStateEnum.Disputed ? FeedbackText.State(finding.State) : FeedbackText.Disposition(finding.Disposition);
                view.Link(context.Loc.T(outcome), (disputed ? FeedbackText.DisputeSign : FeedbackText.FindingSign) + " " + LongText.Start(finding.Scenario, 160), () => context.Navigate(FeedbackLinks.Finding(id)));
            }

            if (findings.TotalRecords > findings.Objects.Count)
                view.Link("", context.Loc.T("All {{count}} findings", LocalizationArgs.Of("count", findings.TotalRecords)), () => context.Navigate(FeedbackLinks.Feedback("findings", lineageId)));
        }

        /// <summary>
        /// What the lineage took, from start to close or so far.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="view">Detail view.</param>
        /// <param name="retro">Retrospective, or null when it could not be read.</param>
        /// <exception cref="ArgumentNullException">Thrown when the context or the view is null.</exception>
        public static void Retrospective(TuiContext context, LinkDetailView view, LineageRetrospective? retro)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(view);
            if (retro == null) return;
            LocalizationService loc = context.Loc;
            view.Section(retro.Final ? "What it took" : "What it took so far");
            view.Row("Time", Span(loc, retro.ElapsedMs));
            view.Row("Missions", loc.FormatNumber(retro.Missions) + (retro.MissionsFailed > 0 ? ", " + loc.T("{{count}} failed", LocalizationArgs.Of("count", retro.MissionsFailed)) : ""));
            view.Row("Rework rounds", loc.FormatNumber(retro.ReworkRounds));
            if (retro.Findings.Recorded && retro.Findings.Total > 0)
                view.Row("Findings", loc.T("{{total}} in all: {{fixed}} fixed, {{rejected}} rejected, {{deferred}} put off, {{open}} open", Counts(retro.Findings)));
            if (retro.Disputes > 0) view.Row("Disputes", loc.FormatNumber(retro.Disputes));
            if (retro.Escalations > 0) view.Row("Escalations", loc.FormatNumber(retro.Escalations));
            if (retro.GuardTrips > 0) view.Row("Limits reached", loc.FormatNumber(retro.GuardTrips));
            view.Row("Decisions by people", loc.FormatNumber(retro.AttentionActs) + (retro.AttentionWaitedMs > 0 ? ", " + loc.T("waited {{time}} in all", LocalizationArgs.Of("time", Span(loc, retro.AttentionWaitedMs))) : ""));
            view.Row("Tokens", loc.FormatNumber(retro.Tokens));
        }

        #endregion

        #region Private-Methods

        private static Dictionary<string, object?> Counts(RetrospectiveFindings findings)
        {
            Dictionary<string, object?> counts = LocalizationArgs.Of("total", findings.Total, "fixed", findings.Fixed);
            foreach (KeyValuePair<string, object?> count in LocalizationArgs.Of("rejected", findings.Rejected, "deferred", findings.Deferred)) counts[count.Key] = count.Value;
            foreach (KeyValuePair<string, object?> count in LocalizationArgs.Of("open", findings.Open)) counts[count.Key] = count.Value;
            return counts;
        }

        private static string Span(ITextLocalizer loc, long milliseconds)
        {
            TimeSpan span = TimeSpan.FromMilliseconds(milliseconds);
            if (span.TotalDays >= 1) return loc.T("{{days}} d {{hours}} h", LocalizationArgs.Of("days", (int)span.TotalDays, "hours", span.Hours));
            if (span.TotalHours >= 1) return loc.T("{{hours}} h {{minutes}} min", LocalizationArgs.Of("hours", (int)span.TotalHours, "minutes", span.Minutes));
            return span.TotalMinutes >= 1 ? loc.T("{{minutes}} min", LocalizationArgs.Of("minutes", (int)span.TotalMinutes)) : loc.T("{{seconds}} s", LocalizationArgs.Of("seconds", (int)span.TotalSeconds));
        }

        #endregion
    }
}
