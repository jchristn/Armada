namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Tui.Text;

    /// <summary>
    /// The words for duties, the same ones the dashboard uses (its lib/duties.ts).
    /// </summary>
    internal static class DutyText
    {
        /// <summary>
        /// What a duty is, for the first place a screen names one. English, for translation.
        /// </summary>
        internal const string Explanation = "A duty is the kind of work a stage asks for. It decides what the employee must submit, which tools it gets and how Armada recovers a failed stage.";

        /// <summary>
        /// What to say about an employee that has the duty General. English, for translation.
        /// </summary>
        internal const string GeneralNotice = "General has no output contract, so Armada cannot check what this employee hands in. Edit the employee and choose the duty that fits its work.";

        private const string _NamePrefix = "Duty name: ";

        /// <summary>
        /// The name of a duty. Duties have catalog keys of their own, because words such as "Plan" already stand for
        /// something else there (a pricing plan).
        /// </summary>
        internal static string Name(DutyEnum duty, Func<string, string> translate)
        {
            string label = duty == DutyEnum.ReviewUsability ? "Review usability" : duty.ToString();
            string translated = translate(_NamePrefix + label);
            return translated.Length == 0 || translated.Contains(_NamePrefix, StringComparison.Ordinal) ? translate(label) : translated;
        }

        /// <summary>
        /// The names of several duties in one line.
        /// </summary>
        internal static string Names(IEnumerable<DutyEnum> duties, Func<string, string> translate)
        {
            return String.Join(", ", duties.Select(duty => Name(duty, translate)));
        }

        /// <summary>
        /// The names of several duties for a cell of the given width: all of them when they fit, otherwise the first
        /// and how many more ("Manage +1").
        /// </summary>
        internal static string Fit(IReadOnlyList<DutyEnum> duties, int width, Func<string, string> translate)
        {
            string all = Names(duties, translate);
            if (duties.Count < 2 || TextCells.Width(all) <= width) return all;
            return Name(duties[0], translate) + " +" + (duties.Count - 1).ToString(CultureInfo.CurrentCulture);
        }
    }
}
