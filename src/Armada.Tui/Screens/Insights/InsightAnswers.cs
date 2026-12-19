namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// The five questions of the overview, answered in sentences from the reports. Every number in them is the one the Admiral
    /// wrote, and a question without enough data says so.
    /// </summary>
    public static class InsightAnswers
    {
        #region Public-Methods

        /// <summary>
        /// How much attention the work took, beside the range before.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="report">Attention view, or null when it could not be read.</param>
        /// <returns>Answer.</returns>
        public static InsightAnswer Attention(TuiContext context, InsightsReport? report)
        {
            InsightAnswer answer = new InsightAnswer { Question = "How much of my attention did the work take?", Evidence = "Attention", Route = InsightLinks.Tab("attention") };
            if (report == null) return Unread(context, answer);
            foreach (string id in new[] { "attentionPerChange", "attentionActs" })
            {
                InsightComparison? comparison = report.Comparisons.FirstOrDefault(c => c.DefinitionId == id);
                if (comparison != null) answer.Lines.Add(InsightText.Comparison(context.Loc, comparison).TrimEnd('.') + ".");
            }

            if (answer.Lines.Count == 0) answer.Lines.Add(context.Loc.T("Nothing happened in this range."));

            return answer;
        }

        /// <summary>
        /// Who has a first-pass rate that lies clearly below that of the whole.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="report">People view, or null when it could not be read.</param>
        /// <returns>Answer.</returns>
        public static InsightAnswer Struggling(TuiContext context, InsightsReport? report)
        {
            InsightAnswer answer = new InsightAnswer { Question = "Which employee is struggling?", Evidence = "Scorecards", Route = InsightLinks.Tab("people", "People/by_employee") };
            if (report == null) return Unread(context, answer);
            InsightValue? all = report.Values.GetValueOrDefault("firstPassRate");
            if (all == null || all.Unavailable || all.Withheld || !all.Value.HasValue)
            {
                answer.Lines.Add(context.Loc.T("Too few missions were reviewed to tell."));
                return answer;
            }

            // Below the whole means that even the upper end of the interval is: a low rate over few missions is no finding.
            List<InsightRow> low = Table(report, "by_employee")
                .Where(r => r.Values.TryGetValue("firstPassRate", out InsightValue? v) && !v.Withheld && !v.Unavailable && v.Upper.HasValue && v.Upper < all.Value)
                .OrderBy(r => r.Values["firstPassRate"].Value).ToList();
            string whole = InsightText.Value(context.Loc, all);
            if (low.Count == 0)
            {
                answer.Lines.Add(context.Loc.T("Nobody stands out. The first-pass rate of everyone together is {{value}}.", LocalizationArgs.Of("value", whole)));
                return answer;
            }

            foreach (InsightRow row in low.Take(2))
                answer.Lines.Add(context.Loc.T("{{name}}: {{value}} passed the first review.", LocalizationArgs.Of("name", InsightText.Part(context, "by_employee", row.Key, row.Name), "value", InsightText.Value(context.Loc, row.Values["firstPassRate"]))));
            if (low.Count > 2) answer.Lines.Add(context.Loc.T("{{count}} more lie below everyone together.", LocalizationArgs.Of("count", low.Count - 2)));
            answer.Lines.Add(context.Loc.T("Everyone together: {{value}}.", LocalizationArgs.Of("value", whole)));
            return answer;
        }

        /// <summary>
        /// The newest retune of a report, or null.
        /// </summary>
        /// <param name="report">Organization view.</param>
        /// <returns>Row of the retune.</returns>
        public static InsightRow? LastRetune(InsightsReport? report)
        {
            return report == null ? null : Table(report, "retunes").Where(r => !String.IsNullOrEmpty(r.Group)).OrderByDescending(r => r.Bucket, StringComparer.Ordinal).FirstOrDefault();
        }

        /// <summary>
        /// Whether the last retune helped.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="report">Organization view, or null when it could not be read.</param>
        /// <param name="effect">Effect of the newest retune, or null.</param>
        /// <returns>Answer.</returns>
        public static InsightAnswer Retune(TuiContext context, InsightsReport? report, RevisionEffect? effect)
        {
            InsightAnswer answer = new InsightAnswer { Question = "Did the last retune help?", Evidence = "Retunes", Route = InsightLinks.Tab("organization", "Organization/retunes") };
            if (report == null) return Unread(context, answer);
            if (LastRetune(report) == null) answer.Lines.Add(context.Loc.T("Nobody was retuned in this range."));
            else if (effect == null) return Unread(context, answer);
            else
            {
                List<InsightComparison> moved = effect.Measures.Where(m => m.Verdict == InsightVerdictEnum.Better || m.Verdict == InsightVerdictEnum.Worse).ToList();
                if (moved.Count == 0) moved = effect.Measures.Where(m => m.DefinitionId == "firstPassRate").ToList();
                answer.Lines.Add(RevisionEffects.Title(context, effect) + ".");
                if (moved.Count == 0) answer.Lines.Add(context.Loc.T("There is nothing to compare yet."));
                foreach (InsightComparison measure in moved.Take(2)) answer.Lines.Add(InsightText.Comparison(context.Loc, measure).TrimEnd('.') + ".");
            }

            return answer;
        }

        /// <summary>
        /// What has waited longest for the person.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="report">Attention view, or null when it could not be read.</param>
        /// <returns>Answer.</returns>
        public static InsightAnswer Waiting(TuiContext context, InsightsReport? report)
        {
            InsightAnswer answer = new InsightAnswer { Question = "What has waited longest for me?", Evidence = "Needs You", Route = "/inbox" };
            InsightValue? backlog = report?.Values.GetValueOrDefault("attentionBacklog");
            InsightValue? oldest = report?.Values.GetValueOrDefault("attentionOldest");
            if (backlog == null) return Unread(context, answer);
            if (backlog.Unavailable) answer.Lines.Add(InsightText.Value(context.Loc, backlog));
            else if (backlog.Value == 0) answer.Lines.Add(context.Loc.T("Nothing waits for you."));
            else
            {
                ApprovalItem? first = context.Approvals.Items.OrderBy(i => i.CreatedUtc).FirstOrDefault();
                if (first != null) answer.Lines.Add(first.Title.TrimEnd('.') + ".");
                answer.Lines.Add(context.Loc.T("Open items: {{count}}. The first one has waited {{time}}.", LocalizationArgs.Of("count", InsightText.Value(context.Loc, backlog), "time", InsightText.Value(context.Loc, oldest))));
            }

            return answer;
        }

        /// <summary>
        /// Who used the allowance of the logins.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="report">Capacity view, or null when it could not be read.</param>
        /// <returns>Answer.</returns>
        public static InsightAnswer Allowance(TuiContext context, InsightsReport? report)
        {
            InsightAnswer answer = new InsightAnswer { Question = "Where did the allowance go?", Evidence = "Capacity", Route = InsightLinks.Tab("capacity", "Capacity/allowance_share") };
            if (report == null) return Unread(context, answer);
            InsightTable? table = report.Tables.FirstOrDefault(t => t.Id == "allowance_share");
            List<InsightRow> shares = (table?.Rows ?? new List<InsightRow>()).Where(r => r.Values.TryGetValue("allowanceShare", out InsightValue? v) && v.Value > 0).OrderByDescending(r => r.Values["allowanceShare"].Value).ToList();
            foreach (InsightRow row in shares.Take(3))
            {
                string login = Table(report, "allowance").Concat(Table(report, "by_login")).FirstOrDefault(r => r.Key == row.Group && !String.IsNullOrEmpty(r.Name))?.Name ?? row.Group ?? "";
                answer.Lines.Add(context.Loc.T("{{name}} used {{share}} of what went through {{login}}.", LocalizationArgs.Of("name", InsightText.Part(context, "by_executive", row.Key, row.Name), "share", InsightText.Value(context.Loc, row.Values["allowanceShare"]), "login", login)));
            }

            if (shares.Count == 0) answer.Lines.Add(String.IsNullOrEmpty(table?.Note) ? context.Loc.T("No login recorded tokens in this range.") : InsightText.Note(context.Loc, table!.Note));
            return answer;
        }

        #endregion

        #region Private-Methods

        private static List<InsightRow> Table(InsightsReport report, string id)
        {
            return report.Tables.FirstOrDefault(t => t.Id == id)?.Rows ?? new List<InsightRow>();
        }

        private static InsightAnswer Unread(TuiContext context, InsightAnswer answer)
        {
            answer.Lines.Add(context.Loc.T("This could not be read."));
            return answer;
        }

        #endregion
    }
}
