namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What a retune did: each value of the employee under a revision beside the one before, each rate drawn in its interval.
    /// Two intervals that overlap are no measurable change, and that is said in words.
    /// </summary>
    public static class RevisionEffects
    {
        private const int _Cells = 20;

        /// <summary>
        /// Read the effect of a revision and show it.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="number">Revision.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Show(TuiContext context, string employeeId, int number)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(employeeId);
            ScreenOps.Run(context, () => context.Client.Employees.GetRevisionEffectAsync(employeeId, number), effect =>
            {
                if (effect == null) return;
                ViewerModal modal = ScreenOps.ShowText(context, "Did it help?", Text(context, effect));
                modal.WidthRatio = 0.9;
                modal.HeightRatio = 0.9;
            }, "The comparison could not be read.");
        }

        /// <summary>
        /// The revision number in the name of a retune, such as "Ada r3".
        /// </summary>
        /// <param name="name">Name of the row.</param>
        /// <returns>Number, or 0.</returns>
        public static int NumberOf(string? name)
        {
            int at = name?.LastIndexOf(" r", StringComparison.Ordinal) ?? -1;
            return at >= 0 && Int32.TryParse(name.AsSpan(at + 2), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : 0;
        }

        /// <summary>
        /// An effect as text with its marks.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="effect">Effect.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Text(TuiContext context, RevisionEffect effect)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(effect);
            List<string> lines = new List<string> { Title(context, effect) };
            if (!effect.PreviousNumber.HasValue) lines.Add(context.Loc.T("Nothing to compare with"));
            lines.Add(Sentence(context, effect));
            if (effect.Measures.Any(m => IsRate(m))) lines.Add(context.Loc.T("Each scale runs from 0% to 100%. The brackets are the interval the rate lies in."));
            string before = context.Loc.T("Before");
            string after = context.Loc.T("After");
            int label = Math.Max(TextCells.Width(before), TextCells.Width(after));
            foreach (InsightComparison measure in effect.Measures)
            {
                string verdict = InsightText.Verdict(measure.Verdict);
                lines.Add("");
                lines.Add(InsightText.Name(context.Loc, measure.DefinitionId) + (verdict.Length == 0 ? "" : ": " + context.Loc.T(verdict)));
                lines.Add(Line(context, before, label, measure.Before, IsRate(measure)));
                lines.Add(Line(context, after, label, measure.After, IsRate(measure)));
            }

            foreach (RetuneTrial trial in effect.Trials.Where(t => !String.IsNullOrEmpty(t.Summary)))
            {
                lines.Add("");
                lines.Add(context.Loc.T("Trial") + ": " + trial.Summary);
            }

            return String.Join("\n", lines);
        }

        /// <summary>
        /// The revision and the one it is compared with.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="effect">Effect.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Title(TuiContext context, RevisionEffect effect)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(effect);
            return effect.PreviousNumber.HasValue
                ? context.Loc.T("{{name}}, revision {{number}} beside revision {{previous}}", LocalizationArgs.Of("name", effect.EmployeeName, "number", effect.Number, "previous", effect.PreviousNumber.Value))
                : context.Loc.T("{{name}}, revision {{number}}", LocalizationArgs.Of("name", effect.EmployeeName, "number", effect.Number));
        }

        /// <summary>
        /// Whether the revision helped, in one sentence.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="effect">Effect.</param>
        /// <returns>Sentence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Sentence(TuiContext context, RevisionEffect effect)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(effect);
            string Names(InsightVerdictEnum verdict) => String.Join(", ", effect.Measures.Where(m => m.Verdict == verdict).Select(m => InsightText.Name(context.Loc, m.DefinitionId)));
            string better = Names(InsightVerdictEnum.Better);
            string worse = Names(InsightVerdictEnum.Worse);
            if (better.Length > 0 && worse.Length > 0) return context.Loc.T("In part. Better: {{better}}. Worse: {{worse}}.", LocalizationArgs.Of("better", better, "worse", worse));
            if (better.Length > 0) return context.Loc.T("Yes. Better: {{better}}.", LocalizationArgs.Of("better", better));
            if (worse.Length > 0) return context.Loc.T("No. Worse: {{worse}}.", LocalizationArgs.Of("worse", worse));
            return context.Loc.T("It is too early to say. There is no measurable change yet.");
        }

        private static bool IsRate(InsightComparison measure)
        {
            return InsightText.Definition(measure.DefinitionId)?.Unit == InsightUnitEnum.Rate;
        }

        private static string Line(TuiContext context, string label, int width, InsightValue? value, bool rate)
        {
            string text = InsightText.Value(context.Loc, value);
            if (!rate) return "  " + TextCells.PadRight(label, width) + "  " + text;
            bool known = value != null && value.Value.HasValue && !value.Unavailable && !value.Withheld;
            string mark = known ? ChartMark.Interval(value!.Value!.Value, value.Lower ?? Double.NaN, value.Upper ?? Double.NaN, _Cells, context.Theme.Current.AsciiBorders) : new string(' ', _Cells);
            return "  " + TextCells.PadRight(label, width) + "  " + mark + "  " + text;
        }
    }
}
