namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Screens.Feedback;
    using Armada.Tui.Screens.Guards;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;

    /// <summary>
    /// Insights in words. A value is shown as the text the Admiral wrote for it, so every client shows the same number: in
    /// English as it is, in another language with its few words and its separators exchanged and its digits untouched.
    /// </summary>
    public static class InsightText
    {
        #region Private-Members

        private static readonly Regex _Part = new Regex(@"^(\S+) (of|for) (\S+?)(?: \((.+)\))?$", RegexOptions.CultureInvariant);
        private static readonly Regex _Measured = new Regex(@"^(.+) \(90th percentile (.+), (\S+) measured\)$", RegexOptions.CultureInvariant);
        private static readonly Regex _Separators = new Regex(@"(?<=\d)[.,](?=\d)", RegexOptions.CultureInvariant);
        private static readonly Lazy<Dictionary<string, InsightDefinition>> _Definitions =
            new Lazy<Dictionary<string, InsightDefinition>>(() => InsightsService.Definitions().ToDictionary(d => d.Id, StringComparer.Ordinal));

        #endregion

        #region Public-Methods

        /// <summary>
        /// The definition of a value, or null when this version does not know it.
        /// </summary>
        /// <param name="id">Definition id.</param>
        /// <returns>Definition.</returns>
        public static InsightDefinition? Definition(string? id)
        {
            return id != null && _Definitions.Value.TryGetValue(id, out InsightDefinition? definition) ? definition : null;
        }

        /// <summary>
        /// The name of a value.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="id">Definition id.</param>
        /// <returns>Name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Name(ITextLocalizer loc, string id)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(id);
            return loc.T(Definition(id)?.Name ?? id);
        }

        /// <summary>
        /// A value in words.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="value">Value, or null when the row has none.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the localizer is null.</exception>
        public static string Value(LocalizationService loc, InsightValue? value)
        {
            ArgumentNullException.ThrowIfNull(loc);
            if (value == null) return loc.T("no value");
            if (loc.Locale == "en") return value.Text;
            if (value.Unavailable) return loc.T("Unavailable: {{reason}}", LocalizationArgs.Of("reason", loc.T(value.UnavailableReason ?? "")));
            return Words(loc, value.Text);
        }

        /// <summary>
        /// A value in words that fit a column: the interval goes first, then the share. The counts stay.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="value">Value, or null.</param>
        /// <param name="width">Cells there are.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the localizer is null.</exception>
        public static string Fit(LocalizationService loc, InsightValue? value, int width)
        {
            string full = Value(loc, value);
            if (value == null) return Armada.Tui.Text.TextCells.Width(full) <= width ? full : "-";
            if (value.Unavailable) return Armada.Tui.Text.TextCells.Width(full) <= width ? full : loc.T("unavailable");
            if (Armada.Tui.Text.TextCells.Width(full) <= width) return full;
            Match measured = _Measured.Match(value.Text);
            if (measured.Success) return Numbers(loc, measured.Groups[1].Value);
            Match part = _Part.Match(value.Text);
            if (!part.Success) return full;
            string counts = Counts(loc, part);
            if (value.Withheld) return counts;
            string shorter = counts + " (" + Numbers(loc, part.Groups[4].Value.Split(", ")[0]) + ")";
            return Armada.Tui.Text.TextCells.Width(shorter) <= width ? shorter : counts;
        }

        /// <summary>
        /// The verdict of a comparison, in a word or two.
        /// </summary>
        /// <param name="verdict">Verdict.</param>
        /// <returns>English text; empty for a value without an interval, which is not judged.</returns>
        public static string Verdict(InsightVerdictEnum verdict)
        {
            switch (verdict)
            {
                case InsightVerdictEnum.Better: return "better";
                case InsightVerdictEnum.Worse: return "worse";
                case InsightVerdictEnum.NoMeasurableChange: return "no measurable change yet";
                case InsightVerdictEnum.NotEnoughData: return "not enough data yet";
                case InsightVerdictEnum.Unavailable: return "unavailable";
                default: return "";
            }
        }

        /// <summary>
        /// A comparison with the range before, as a sentence.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="comparison">Comparison.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Comparison(LocalizationService loc, InsightComparison comparison)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(comparison);
            if (loc.Locale == "en") return comparison.Text;
            string name = Name(loc, comparison.DefinitionId);
            if (comparison.Verdict == InsightVerdictEnum.Unavailable) return name + ": " + Value(loc, comparison.After != null && comparison.After.Unavailable ? comparison.After : comparison.Before);
            string values = loc.T("{{after}}, before that {{before}}", LocalizationArgs.Of("after", Value(loc, comparison.After), "before", Value(loc, comparison.Before)));
            return Verdict(comparison.Verdict).Length == 0 ? name + ": " + values : name + ": " + loc.T(Verdict(comparison.Verdict)) + ", " + values;
        }

        /// <summary>
        /// The name of a row or of a part of a stack.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="tableId">Table id.</param>
        /// <param name="key">Key of the row.</param>
        /// <param name="name">Name the Admiral gave, or null.</param>
        /// <returns>Name in the language of the person.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static string Part(TuiContext context, string? tableId, string? key, string? name)
        {
            ArgumentNullException.ThrowIfNull(context);
            ITextLocalizer loc = context.Loc;
            string code = key ?? "";
            if (!String.IsNullOrEmpty(name) && code != "direct" && code != "unattributed") return name!.StartsWith("Revision ", StringComparison.Ordinal) ? loc.T("Revision {{number}}", LocalizationArgs.Of("number", name.Substring(9))) : name;
            string table = tableId ?? "";
            if (table.StartsWith("by_kind", StringComparison.Ordinal) || table.Length == 0) return loc.T(InsightWords.Part(code));
            if (table == "by_duty" && Enum.TryParse(code, out DutyEnum duty)) return DutyText.Name(duty, loc.T);
            if (table.StartsWith("by_disposition", StringComparison.Ordinal) && Enum.TryParse(code, out FindingDispositionEnum disposition)) return loc.T(FeedbackText.Disposition(disposition));
            if (table.StartsWith("by_guard", StringComparison.Ordinal) && Enum.TryParse(code, out GuardEnum guard)) return loc.T(GuardText.Name(guard));
            if (table.StartsWith("by_outcome", StringComparison.Ordinal) && Enum.TryParse(code, out WakeOutcomeEnum outcome)) return loc.T(WakeText.Outcome(outcome));
            if (table.StartsWith("by_level", StringComparison.Ordinal) && Enum.TryParse(code, out EscalationLevelEnum level)) return loc.T(FeedbackText.Level(level));
            if (table == "by_gate" && Enum.TryParse(code, out MissionWaitGateEnum gate)) return loc.T(MissionWaitText.GateLabel(gate));
            int colon = code.IndexOf(':');
            if (colon > 0 && Enum.TryParse(code.Substring(colon + 1), out AgentTaskStateEnum state)) return loc.T(code.Substring(0, colon)) + ", " + loc.T(AgentTaskText.State(state));
            return loc.T(InsightWords.Part(code));
        }

        /// <summary>
        /// A note of a report or of a table.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="note">English note.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the localizer is null.</exception>
        public static string Note(ITextLocalizer loc, string? note)
        {
            ArgumentNullException.ThrowIfNull(loc);
            if (String.IsNullOrEmpty(note)) return "";
            Match hours = Regex.Match(note, @"^Hours are those of (.+)\.$", RegexOptions.CultureInvariant);
            if (hours.Success) return loc.T("Hours are those of {{zone}}.", LocalizationArgs.Of("zone", hours.Groups[1].Value));
            Match days = Regex.Match(note, @"^Days before (\S+) were not rolled up\.", RegexOptions.CultureInvariant);
            if (days.Success) return loc.T("Days before {{day}} were not counted yet. They are left out and not taken as zero.", LocalizationArgs.Of("day", days.Groups[1].Value));
            // The Admiral names a route of the API here; the person at a terminal opens the row.
            if (note.Contains("GET /api/", StringComparison.Ordinal)) return loc.T("Open a retune to see it beside the revision before it.");
            return loc.T(note);
        }

        /// <summary>
        /// A day as the Admiral wrote it, in the order of the person's language: "Dec 19" for "2026-12-19".
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="day">Day, year first.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the localizer is null.</exception>
        public static string Day(LocalizationService loc, string? day)
        {
            ArgumentNullException.ThrowIfNull(loc);
            return DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed) ? parsed.ToString(loc.Culture.DateTimeFormat.MonthDayPattern.Replace("MMMM", "MMM", StringComparison.Ordinal), loc.Culture) : day ?? "";
        }

        /// <summary>
        /// A number for the top of a scale, in the unit of its value.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="unit">Unit.</param>
        /// <param name="value">Number.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the localizer is null.</exception>
        public static string Scale(LocalizationService loc, InsightUnitEnum unit, double value)
        {
            ArgumentNullException.ThrowIfNull(loc);
            switch (unit)
            {
                case InsightUnitEnum.Rate: return Math.Round(value * 100).ToString("0", loc.Culture) + "%";
                case InsightUnitEnum.Ratio: return value.ToString("0.00", loc.Culture);
                case InsightUnitEnum.Milliseconds: return MissionWaitText.Duration(value / 1000);
                case InsightUnitEnum.Usd: return "$" + value.ToString("N2", loc.Culture);
                case InsightUnitEnum.Tokens: return TokenUsageFormat.Tokens(value);
                default: return loc.FormatNumber((long)Math.Round(value));
            }
        }

        #endregion

        #region Private-Methods

        private static string Words(LocalizationService loc, string text)
        {
            Match measured = _Measured.Match(text);
            if (measured.Success)
                return loc.T("{{median}} (90th percentile {{p90}}, {{count}} measured)", LocalizationArgs.Of("median", Numbers(loc, measured.Groups[1].Value), "p90", Numbers(loc, measured.Groups[2].Value), "count", Numbers(loc, measured.Groups[3].Value)));
            Match part = _Part.Match(text);
            if (!part.Success) return Numbers(loc, text);
            string counts = Counts(loc, part);
            if (!part.Groups[4].Success) return counts;
            string inner = part.Groups[4].Value;
            if (inner == "too few for a rate") return counts + " (" + loc.T(inner) + ")";
            Match range = Regex.Match(inner, @"^(\S+), (\S+) to (\S+)$", RegexOptions.CultureInvariant);
            return counts + " (" + (range.Success
                ? loc.T("{{rate}}, {{low}} to {{high}}", LocalizationArgs.Of("rate", Numbers(loc, range.Groups[1].Value), "low", Numbers(loc, range.Groups[2].Value), "high", Numbers(loc, range.Groups[3].Value)))
                : Numbers(loc, inner)) + ")";
        }

        private static string Counts(LocalizationService loc, Match part)
        {
            return loc.T(part.Groups[2].Value == "of" ? "{{part}} of {{total}}" : "{{part}} for {{total}}", LocalizationArgs.Of("part", Numbers(loc, part.Groups[1].Value), "total", Numbers(loc, part.Groups[3].Value)));
        }

        private static string Numbers(LocalizationService loc, string text)
        {
            NumberFormatInfo format = loc.Culture.NumberFormat;
            return _Separators.Replace(text, m => m.Value == "." ? format.NumberDecimalSeparator : format.NumberGroupSeparator);
        }

        #endregion
    }
}
