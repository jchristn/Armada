namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// Ranges of Insights, as the Admiral takes them.
    /// </summary>
    public static class InsightRange
    {
        /// <summary>
        /// Range keys and their English labels, shortest first.
        /// </summary>
        public static readonly IReadOnlyList<KeyValuePair<string, string>> All = new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("7d", "Last 7 days"),
            new KeyValuePair<string, string>("30d", "Last 30 days"),
            new KeyValuePair<string, string>("12w", "Last 12 weeks"),
            new KeyValuePair<string, string>("26w", "Last 26 weeks"),
            new KeyValuePair<string, string>("52w", "Last 52 weeks")
        };

        /// <summary>
        /// The range a route asks for, or seven days.
        /// </summary>
        /// <param name="key">Range of the query.</param>
        /// <returns>Range key.</returns>
        public static string Of(string? key)
        {
            return All.Any(r => r.Key == key) ? key! : All[0].Key;
        }

        /// <summary>
        /// The range before a range, in English words.
        /// </summary>
        /// <param name="key">Range.</param>
        /// <returns>Text, such as "the 7 days before".</returns>
        public static string Before(string? key)
        {
            switch (Of(key))
            {
                case "30d": return "the 30 days before";
                case "12w": return "the 12 weeks before";
                case "26w": return "the 26 weeks before";
                case "52w": return "the 52 weeks before";
                default: return "the 7 days before";
            }
        }

        /// <summary>
        /// What a screen says under its title: the days that are counted, whose days they are, and how fresh the count is.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="report">Report.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Describe(TuiContext context, InsightsReport report)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(report);
            string days = context.Loc.T("{{from}} to {{to}}, days in {{zone}}", LocalizationArgs.Of("from", InsightText.Day(context.Loc, report.Period.From), "to", InsightText.Day(context.Loc, report.Period.To), "zone", report.TimeZone));
            return report.RolledUtc.HasValue ? days + ", " + context.Loc.T("counted {{when}}", LocalizationArgs.Of("when", context.Loc.FormatRelative(report.RolledUtc.Value, context.Clock.UtcNow))) : days;
        }
    }
}
