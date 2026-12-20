namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Client.Localization;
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
            if (value == null) return loc.T("Unavailable");
            if (loc.Locale == "en") return Estimate(loc, value, value.Text);
            if (value.Unavailable) return loc.T("Unavailable: {{reason}}", LocalizationArgs.Of("reason", Note(loc, value.UnavailableReason)));
            return Estimate(loc, value, Words(loc, value.Text));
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
                case InsightVerdictEnum.Better: return "Better";
                case InsightVerdictEnum.Worse: return "Worse";
                case InsightVerdictEnum.NoMeasurableChange: return "No measurable change yet";
                case InsightVerdictEnum.NotEnoughData: return "Too little to compare";
                case InsightVerdictEnum.Unavailable: return "Nothing to compare with";
                default: return "";
            }
        }

        /// <summary>
        /// Both values of a comparison; when nothing was measured before ("0 of 0"), it says so instead of a value.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="comparison">Comparison.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string BeforeAfter(LocalizationService loc, InsightComparison comparison)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(comparison);
            InsightValue before = comparison.Before;
            bool empty = before == null || before.Unavailable || before.Denominator == 0 || (before.Value == null && before.Numerator == null);
            if (empty) return loc.T("{{measure}}: {{after}} after, nothing to compare with before.", LocalizationArgs.Of("measure", Name(loc, comparison.DefinitionId), "after", Value(loc, comparison.After)));
            return loc.T("{{measure}}: {{before}} before, {{after}} after.", LocalizationArgs.Of("measure", Name(loc, comparison.DefinitionId), "before", Value(loc, comparison.Before), "after", Value(loc, comparison.After)));
        }

        /// <summary>
        /// A comparison: both values, and the verdict when it says something.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="comparison">Comparison.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Comparison(LocalizationService loc, InsightComparison comparison)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(comparison);
            string values = BeforeAfter(loc, comparison);
            string verdict = Verdict(comparison.Verdict);
            return verdict.Length == 0 ? values : values + " " + loc.T(verdict) + ".";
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
            if (tableId == "by_duty" && Enum.TryParse(code, out DutyEnum duty)) return DutyText.Name(duty, loc.T);
            int colon = code.IndexOf(':');
            if (colon > 0) return loc.T("{{direction}}: {{state}}", LocalizationArgs.Of("direction", loc.T(InsightWords.Part("by_direction", code.Substring(0, colon))), "state", loc.T(InsightWords.Part("state", code.Substring(colon + 1)))));
            return loc.T(InsightWords.Part(tableId, code));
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
            Match days = Regex.Match(note, @"^Days before (\S+) were not rolled up\. They are left out, not counted as zero\.$", RegexOptions.CultureInvariant);
            if (days.Success) return loc.T("Days before {{day}} were not rolled up. They are left out, not counted as zero.", LocalizationArgs.Of("day", days.Groups[1].Value));
            Match part = Regex.Match(note, @"^Only (\d+) of the (\d+) days before were counted, so there is nothing to compare with\.$", RegexOptions.CultureInvariant);
            if (part.Success) return loc.T("Only {{counted}} of the {{days}} days before were counted, so there is nothing to compare with.", LocalizationArgs.Of("counted", part.Groups[1].Value, "days", part.Groups[2].Value));
            Match kept = Regex.Match(note, @"^It is measured on rows that are kept for (\d+) days, and the range begins before (\S+)\.$", RegexOptions.CultureInvariant);
            if (kept.Success) return loc.T("It is measured on rows that are kept for {{days}} days, and the range begins before {{day}}.", LocalizationArgs.Of("days", kept.Groups[1].Value, "day", kept.Groups[2].Value));
            return loc.T(InsightWords.Note(note));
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
                return loc.T("{{median}} (90th percentile {{high}}, {{count}} measured)", LocalizationArgs.Of("median", Numbers(loc, measured.Groups[1].Value), "high", Numbers(loc, measured.Groups[2].Value), "count", Numbers(loc, measured.Groups[3].Value)));
            Match part = _Part.Match(text);
            if (!part.Success) return Numbers(loc, text);
            string top = Numbers(loc, part.Groups[1].Value);
            string whole = Numbers(loc, part.Groups[3].Value);
            bool of = part.Groups[2].Value == "of";
            if (!part.Groups[4].Success) return Counts(loc, part);
            string inner = part.Groups[4].Value;
            if (inner == "too few for a rate") return loc.T(of ? "{{part}} of {{whole}} (too few for a rate)" : "{{part}} for {{whole}} (too few for a rate)", LocalizationArgs.Of("part", top, "whole", whole));
            Match range = Regex.Match(inner, @"^(\S+?)%?, (\S+) to (\S+)$", RegexOptions.CultureInvariant);
            if (!range.Success) return loc.T("{{part}} for {{whole}} ({{rate}})", LocalizationArgs.Of("part", top, "whole", whole, "rate", Numbers(loc, inner)));
            return loc.T(of ? "{{part}} of {{whole}} ({{rate}}%, {{low}} to {{high}})" : "{{part}} for {{whole}} ({{rate}}, {{low}} to {{high}})",
                LocalizationArgs.Of("part", top, "whole", whole, "rate", Numbers(loc, range.Groups[1].Value), "low", Numbers(loc, range.Groups[2].Value), "high", Numbers(loc, range.Groups[3].Value)));
        }

        private static string Estimate(LocalizationService loc, InsightValue value, string text)
        {
            return value.Estimated ? loc.T("{{value}} (estimate)", LocalizationArgs.Of("value", text)) : text;
        }

        private static string Counts(LocalizationService loc, Match part)
        {
            return loc.T(part.Groups[2].Value == "of" ? "{{part}} of {{whole}}" : "{{part}} for {{whole}}", LocalizationArgs.Of("part", Numbers(loc, part.Groups[1].Value), "whole", Numbers(loc, part.Groups[3].Value)));
        }

        private static string Numbers(LocalizationService loc, string text)
        {
            NumberFormatInfo format = loc.Culture.NumberFormat;
            return _Separators.Replace(text, m => m.Value == "." ? format.NumberDecimalSeparator : format.NumberGroupSeparator);
        }

        #endregion
    }
}
