namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Approvals;
    using Armada.Tui.Services;

    /// <summary>
    /// The five questions of the overview, answered by the rules in docs/INSIGHTS.md that every client follows. A row or a
    /// sentence is picked here and nothing is computed. The first line answers, the others say what that rests on.
    /// </summary>
    public static class InsightAnswers
    {
        #region Private-Members

        private const string _Good = "+";
        private const string _Bad = "!";

        #endregion

        #region Public-Methods

        /// <summary>
        /// How much attention the work took, beside the range before.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="report">Attention view, or null when it could not be read.</param>
        /// <param name="range">Range key.</param>
        /// <returns>Answer.</returns>
        public static InsightAnswer Attention(TuiContext context, InsightsReport? report, string range)
        {
            InsightAnswer answer = new InsightAnswer { Question = "How much of my attention did it take?", Evidence = "Attention", Route = InsightLinks.Tab("attention") };
            if (report == null) return Unread(context, answer);
            LocalizationService loc = context.Loc;
            InsightValue? acts = report.Values.GetValueOrDefault("attentionActs");
            if (acts == null || acts.Unavailable) return Say(answer, loc.T("There is no number yet."), acts == null ? null : InsightText.Value(loc, acts));
            InsightComparison? ratio = report.Comparisons.FirstOrDefault(c => c.DefinitionId == "attentionPerChange");
            InsightValue? before = report.Comparisons.FirstOrDefault(c => c.DefinitionId == "attentionActs")?.Before;
            long count = acts.Numerator ?? 0;
            Say(answer, before != null && !before.Unavailable
                ? loc.T("{count, plural, =0 {Nobody had to act} one {People acted once} other {People acted # times}}, against {{before}} in {{past}}.", LocalizationArgs.Of("count", count, "before", InsightText.Value(loc, before), "past", loc.T(InsightRange.Before(range))))
                : loc.T("{count, plural, =0 {Nobody had to act.} one {People acted once.} other {People acted # times.}}", LocalizationArgs.Of("count", count)));
            answer.Lines.Add(loc.T(Changed(ratio?.Verdict)));
            if (ratio != null) answer.Lines.Add(loc.T("Acts for each change: {{after}}. Before: {{before}}.", LocalizationArgs.Of("after", InsightText.Value(loc, ratio.After), "before", InsightText.Value(loc, ratio.Before))));
            InsightValue? open = report.Values.GetValueOrDefault("attentionBacklog");
            if (open != null && !open.Unavailable) answer.Lines.Add(Waits(loc, open.Numerator ?? 0));
            answer.Sign = ratio?.Verdict == InsightVerdictEnum.Better ? _Good : ratio?.Verdict == InsightVerdictEnum.Worse ? _Bad : "";
            return answer;
        }

        /// <summary>
        /// Whose rate lies clearly on the wrong side of that of everybody together.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="report">People view, or null when it could not be read.</param>
        /// <returns>Answer.</returns>
        public static InsightAnswer Struggling(TuiContext context, InsightsReport? report)
        {
            InsightAnswer answer = new InsightAnswer { Question = "Which employee is struggling?", Evidence = "People", Route = InsightLinks.Tab("people", "People/by_employee") };
            if (report == null) return Unread(context, answer);
            LocalizationService loc = context.Loc;
            List<InsightRow> rows = Table(report, "by_employee");
            foreach (string measure in new[] { "firstPassRate", "failureRate" })
            {
                bool first = measure == "firstPassRate";
                InsightRow? row = Behind(report, rows, measure, first);
                if (row == null) continue;
                answer.Sign = _Bad;
                return Say(answer,
                    loc.T(first ? "{{name}}: its work passes the first review less often than that of the others." : "{{name}}: its missions fail more often than those of the others.", LocalizationArgs.Of("name", Name(context, row))),
                    loc.T(first ? "Passed the first review: {{own}}. Everybody together: {{all}}." : "Failed: {{own}}. Everybody together: {{all}}.", LocalizationArgs.Of("own", InsightText.Value(loc, row.Values[measure]), "all", InsightText.Value(loc, report.Values[measure]))));
            }

            InsightRow? lowest = rows.Where(r => r.Values.GetValueOrDefault("firstPassRate")?.Value != null).OrderBy(r => r.Values["firstPassRate"].Value).FirstOrDefault();
            if (lowest == null) return Say(answer, loc.T("There is too little reviewed work to say."), loc.T("A rate needs at least five reviewed missions of one employee. A longer range may have them."));
            return Say(answer, loc.T("Nobody stands out."), loc.T("The lowest first-pass rate is that of {{name}}: {{rate}}. It is not measurably lower than that of everybody together: {{all}}.",
                LocalizationArgs.Of("name", Name(context, lowest), "rate", InsightText.Value(loc, lowest.Values["firstPassRate"]), "all", InsightText.Value(loc, report.Values.GetValueOrDefault("firstPassRate")))));
        }

        /// <summary>
        /// The newest retune of a report, or null.
        /// </summary>
        /// <param name="report">Organization view.</param>
        /// <returns>Row of the retune.</returns>
        public static InsightRow? LastRetune(InsightsReport? report)
        {
            return report == null ? null : Table(report, "retunes").FirstOrDefault(r => !String.IsNullOrEmpty(r.Group) && RevisionEffects.NumberOf(r.Name) > 0);
        }

        /// <summary>
        /// Whether the last retune helped.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="report">Organization view of 30 days, or null when it could not be read.</param>
        /// <param name="effect">Effect of the newest retune, or null.</param>
        /// <returns>Answer.</returns>
        public static InsightAnswer Retune(TuiContext context, InsightsReport? report, RevisionEffect? effect)
        {
            InsightAnswer answer = new InsightAnswer { Question = "Did the latest retune help?", Evidence = "Retunes", Route = InsightLinks.Tab("organization", "Organization/retunes") + "&range=30d" };
            if (report == null) return Unread(context, answer);
            LocalizationService loc = context.Loc;
            InsightRow? row = LastRetune(report);
            if (row == null) return Say(answer, loc.T("Nobody was retuned in the last 30 days."));
            int number = RevisionEffects.NumberOf(row.Name);
            string when = loc.T("{{name}} was changed on {{day}} (revision {{number}}).", LocalizationArgs.Of("name", row.Name!.Substring(0, row.Name.LastIndexOf(" r", StringComparison.Ordinal)), "day", InsightText.Day(loc, row.Bucket), "number", number));
            if (effect == null) return Say(answer, loc.T("The comparison could not be read."), when);
            List<InsightComparison> better = effect.Measures.Where(m => m.Verdict == InsightVerdictEnum.Better).ToList();
            List<InsightComparison> worse = effect.Measures.Where(m => m.Verdict == InsightVerdictEnum.Worse).ToList();
            List<InsightComparison> shown = better.Concat(worse).ToList();
            if (shown.Count == 0) shown = effect.Measures.Take(1).ToList();
            Say(answer, RevisionEffects.Sentence(context, effect), when);
            answer.Lines.AddRange(shown.Take(2).Select(m => loc.T("{{measure}}: {{before}} before, {{after}} after.", LocalizationArgs.Of("measure", InsightText.Name(loc, m.DefinitionId), "before", InsightText.Value(loc, m.Before), "after", InsightText.Value(loc, m.After)))));
            answer.Sign = better.Count > 0 && worse.Count == 0 ? _Good : worse.Count > 0 && better.Count == 0 ? _Bad : "";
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
            InsightAnswer answer = new InsightAnswer { Question = "What has waited for me the longest?", Evidence = "Needs You", Route = "/inbox" };
            if (report == null) return Unread(context, answer);
            LocalizationService loc = context.Loc;
            InsightValue? open = report.Values.GetValueOrDefault("attentionBacklog");
            InsightValue? oldest = report.Values.GetValueOrDefault("attentionOldest");
            if (open != null && !open.Unavailable && open.Numerator == 0)
            {
                answer.Sign = _Good;
                return Say(answer, loc.T("Nothing waits for you."));
            }

            string count = Waits(loc, open?.Numerator ?? context.Status.Inbox.Count);
            InboxItem? item = context.Status.Inbox.Where(i => i.WaitingSinceUtc != null).OrderBy(i => i.WaitingSinceUtc).FirstOrDefault();
            if (item == null) return oldest == null ? Say(answer, count) : Say(answer, InsightText.Value(loc, oldest), count);
            Say(answer, loc.T("\"{{item}}\" has waited {{time}}.", LocalizationArgs.Of("item", InboxItemText.Title(loc, item), "time", InsightText.Value(loc, oldest))));
            if (!String.IsNullOrEmpty(item.AskedBy)) answer.Lines.Add(loc.T("{{name}} asks.", LocalizationArgs.Of("name", item.AskedBy)));
            answer.Lines.Add(count);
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
            LocalizationService loc = context.Loc;
            List<InsightRow> windows = Table(report, "allowance");
            List<InsightRow> shares = Table(report, "allowance_share");
            // The fullest window is the one that stops work first.
            InsightRow? fullest = windows.Where(r => r.Values.GetValueOrDefault("allowanceUsed")?.Value != null).OrderByDescending(r => r.Values["allowanceUsed"].Value).FirstOrDefault();
            string? evidence = fullest == null ? null : Fullest(context, fullest);
            // The server lists the login with the most tokens first.
            string? login = shares.FirstOrDefault()?.Group;
            InsightRow? top = shares.Where(r => r.Group == login && r.Values.GetValueOrDefault("allowanceShare")?.Value != null).OrderByDescending(r => r.Values["allowanceShare"].Value).FirstOrDefault();
            if (top != null)
                return Say(answer, loc.T("The largest part of {{login}} went to {{name}}: {{share}}.", LocalizationArgs.Of("login", windows.FirstOrDefault(r => r.Key == login)?.Name ?? login ?? "", "name", Name(context, top), "share", InsightText.Value(loc, top.Values["allowanceShare"]))), evidence);
            InsightRow? most = Table(report, "by_executive").Where(r => r.Values.GetValueOrDefault("tokens")?.Value > 0).OrderByDescending(r => r.Values["tokens"].Value).FirstOrDefault();
            return Say(answer, most == null ? loc.T("No tokens were recorded in this time.") : loc.T("{{name}} used the most: {{tokens}} tokens.", LocalizationArgs.Of("name", Name(context, most), "tokens", InsightText.Value(loc, most.Values["tokens"]))), evidence);
        }

        #endregion

        #region Private-Methods

        private static string Changed(InsightVerdictEnum? verdict)
        {
            switch (verdict)
            {
                case InsightVerdictEnum.Better: return "Each shipped change took less attention than before.";
                case InsightVerdictEnum.Worse: return "Each shipped change took more attention than before.";
                case InsightVerdictEnum.NoMeasurableChange: return "For each shipped change that is no measurable difference yet.";
                case InsightVerdictEnum.NotEnoughData: return "Too little shipped to say whether each change took more or less.";
                default: return "There is nothing from before to compare with.";
            }
        }

        // The whole interval lies on the wrong side of that of everybody together; the furthest one is named.
        private static InsightRow? Behind(InsightsReport report, List<InsightRow> rows, string measure, bool low)
        {
            InsightValue? all = report.Values.GetValueOrDefault(measure);
            if (all?.Lower == null || all.Upper == null) return null;
            IEnumerable<InsightRow> behind = rows.Where(r => r.Values.TryGetValue(measure, out InsightValue? own) && own.Value.HasValue && (low ? own.Upper < all.Lower : own.Lower > all.Upper));
            return (low ? behind.OrderBy(r => r.Values[measure].Value) : behind.OrderByDescending(r => r.Values[measure].Value)).FirstOrDefault();
        }

        private static string Fullest(TuiContext context, InsightRow row)
        {
            LocalizationService loc = context.Loc;
            string login = row.Name ?? row.Key;
            string window = InsightText.Part(context, "allowance", row.Group, null);
            string used = InsightText.Value(loc, row.Values["allowanceUsed"]);
            InsightValue? runsOut = row.Values.GetValueOrDefault("windowRunsOutIn");
            return runsOut != null && !runsOut.Unavailable
                ? loc.T("Fullest now: {{login}}, {{window}}, {{used}} used. At this rate it runs out in {{time}}.", LocalizationArgs.Of("login", login, "window", window, "used", used, "time", InsightText.Value(loc, runsOut)))
                : loc.T("Fullest now: {{login}}, {{window}}, {{used}} used. It starts again before it runs out.", LocalizationArgs.Of("login", login, "window", window, "used", used));
        }

        private static string Waits(LocalizationService loc, long count)
        {
            return loc.T("{count, plural, =0 {Nothing waits for you now.} one {One item waits for you now.} other {# items wait for you now.}}", LocalizationArgs.Of("count", count));
        }

        private static string Name(TuiContext context, InsightRow row)
        {
            return InsightText.Part(context, "by_employee", row.Key, row.Name);
        }

        private static List<InsightRow> Table(InsightsReport report, string id)
        {
            return report.Tables.FirstOrDefault(t => t.Id == id)?.Rows ?? new List<InsightRow>();
        }

        private static InsightAnswer Say(InsightAnswer answer, params string?[] lines)
        {
            answer.Lines.AddRange(lines.Where(l => !String.IsNullOrEmpty(l)).Select(l => l!));
            return answer;
        }

        private static InsightAnswer Unread(TuiContext context, InsightAnswer answer)
        {
            return Say(answer, context.Loc.T("This could not be read."));
        }

        #endregion
    }
}
