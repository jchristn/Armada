namespace Armada.Tui.Screens.Plans
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The words for the slices of a plan and for who runs a mission: the fit mark and the sentences that explain it, the size
    /// of a slice, who chose it, and the limits it is compared with. The same words as the dashboard. English catalog keys
    /// unless a localizer is passed.
    /// </summary>
    public static class PlanSliceText
    {
        #region Public-Methods

        /// <summary>
        /// The fit mark of a slice in words, which a person understands without the docs.
        /// </summary>
        /// <param name="result">Result of the check.</param>
        /// <returns>English text.</returns>
        public static string Fit(SliceFitResultEnum result)
        {
            switch (result)
            {
                case SliceFitResultEnum.Fits: return "Fits";
                case SliceFitResultEnum.TooLarge: return "Too large";
                case SliceFitResultEnum.NoCandidate: return "No captain can take it";
                default: return "Size not checked";
            }
        }

        /// <summary>
        /// The fit mark for a narrow column.
        /// </summary>
        /// <param name="result">Result of the check.</param>
        /// <returns>English text.</returns>
        public static string ShortFit(SliceFitResultEnum result)
        {
            switch (result)
            {
                case SliceFitResultEnum.NoCandidate: return "No captain";
                case SliceFitResultEnum.Unknown: return "Not checked";
                default: return Fit(result);
            }
        }

        /// <summary>
        /// How serious a fit mark is. The words always say what the color does.
        /// </summary>
        /// <param name="result">Result of the check.</param>
        /// <returns>Severity.</returns>
        public static StatusSeverityEnum Severity(SliceFitResultEnum result)
        {
            if (Blocks(result)) return StatusSeverityEnum.Error;
            return result == SliceFitResultEnum.Fits ? StatusSeverityEnum.Success : StatusSeverityEnum.Warning;
        }

        /// <summary>
        /// Whether a slice keeps its plan from being dispatched.
        /// </summary>
        /// <param name="result">Result of the check.</param>
        /// <returns>True for a slice that is too large or that nobody can take.</returns>
        public static bool Blocks(SliceFitResultEnum result)
        {
            return result == SliceFitResultEnum.TooLarge || result == SliceFitResultEnum.NoCandidate;
        }

        /// <summary>
        /// Who decided who does a slice.
        /// </summary>
        /// <param name="source">Source of the choice.</param>
        /// <returns>English text.</returns>
        public static string ChosenBy(SliceChoiceSourceEnum source)
        {
            switch (source)
            {
                case SliceChoiceSourceEnum.Planner: return "The plan named them";
                case SliceChoiceSourceEnum.Person: return "A person chose them";
                case SliceChoiceSourceEnum.Executive: return "An executive chose them";
                default: return "Nobody named anyone, so Armada chose";
            }
        }

        /// <summary>
        /// Who chose the captain of a mission, as a reason.
        /// </summary>
        /// <param name="chooser">Who chose.</param>
        /// <returns>English text.</returns>
        public static string Chooser(RoutingChooserEnum chooser)
        {
            switch (chooser)
            {
                case RoutingChooserEnum.Person: return "A person named the captain, the kind of captain or its tier";
                case RoutingChooserEnum.Executive: return "The executive that asked for the work chose it";
                case RoutingChooserEnum.Planner: return "The plan named it for this slice";
                case RoutingChooserEnum.Ladder: return "A weaker captain failed, so the mission moved to a stronger one";
                default: return "Nothing named a captain, so the usual routing chose it";
            }
        }

        /// <summary>
        /// A size in one line: "2 files, 8 steps, 12,000 tokens of context"; empty when no number is known.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="files">Files, or null.</param>
        /// <param name="steps">Steps, or null.</param>
        /// <param name="contextTokens">Tokens of context, or null.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Size(LocalizationService loc, int? files, int? steps, int? contextTokens)
        {
            ArgumentNullException.ThrowIfNull(loc);
            List<string> parts = new List<string>();
            if (files.HasValue) parts.Add(loc.T(files == 1 ? "1 file" : "{{count}} files", LocalizationArgs.Of("count", loc.FormatNumber(files.Value))));
            if (steps.HasValue) parts.Add(loc.T(steps == 1 ? "1 step" : "{{count}} steps", LocalizationArgs.Of("count", loc.FormatNumber(steps.Value))));
            if (contextTokens.HasValue) parts.Add(loc.T("{{count}} tokens of context", LocalizationArgs.Of("count", loc.FormatNumber(contextTokens.Value))));
            return String.Join(", ", parts);
        }

        /// <summary>
        /// The size a slice is expected to have.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="fit">Slice.</param>
        /// <param name="brief">Leave the context out, for a narrow column.</param>
        /// <returns>Translated text, or empty without an estimate.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Estimate(LocalizationService loc, SliceFit fit, bool brief = false)
        {
            ArgumentNullException.ThrowIfNull(fit);
            SliceEstimate? estimate = fit.Estimate;
            if (estimate == null) return "";
            string text = Size(loc, estimate.Files, estimate.Steps, brief ? null : estimate.ContextTokens);
            return text.Length > 0 ? text : Size(loc, null, null, estimate.ContextTokens);
        }

        /// <summary>
        /// The limit a slice is compared with.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="fit">Slice.</param>
        /// <returns>Translated text, or empty when nothing limits it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Limit(LocalizationService loc, SliceFit fit)
        {
            ArgumentNullException.ThrowIfNull(fit);
            return Size(loc, fit.Limit.MaxFiles, fit.Limit.MaxSteps, fit.Limit.MaxContextTokens);
        }

        /// <summary>
        /// Who does a slice.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="fit">Slice.</param>
        /// <returns>Name of the employee, or that nobody is named.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Who(LocalizationService loc, SliceFit fit)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(fit);
            return fit.EmployeeName ?? fit.EmployeeId ?? loc.T("Nobody");
        }

        /// <summary>
        /// Which captain a slice asks for.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="target">Target, or null.</param>
        /// <param name="captainName">Resolves a captain id to a name.</param>
        /// <param name="loginName">Resolves a login id to a label.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Captain(LocalizationService loc, CaptainTarget? target, Func<string, string?> captainName, Func<string, string?> loginName)
        {
            ArgumentNullException.ThrowIfNull(loc);
            if (target == null) return loc.T("Any captain");
            if (target.Kind == CaptainTargetKindEnum.Captain && !String.IsNullOrEmpty(target.CaptainId) && !target.Strict) return captainName?.Invoke(target.CaptainId) ?? target.CaptainId;
            return CaptainTargetText.Describe(loc, target, captainName, loginName);
        }

        /// <summary>
        /// Why a slice has its fit mark, as sentences: what it is compared with, which number is over, and what to do.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="fit">Slice.</param>
        /// <returns>Translated sentences. What the Admiral says about each captain follows as it wrote it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<string> Sentences(LocalizationService loc, SliceFit fit)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(fit);
            string size = Estimate(loc, fit);
            string limit = Limit(loc, fit);
            List<string> lines = new List<string>();
            switch (fit.Result)
            {
                case SliceFitResultEnum.Fits:
                    lines.Add(loc.T("Its size is inside what {{name}} does reliably: {{limit}}.", LocalizationArgs.Of("name", fit.EmployeeName ?? loc.T("the employee"), "limit", limit)));
                    return lines;
                case SliceFitResultEnum.TooLarge:
                    lines.Add(loc.T("It is expected to take {{size}}, and the limit is {{limit}}.", LocalizationArgs.Of("size", size, "limit", limit)));
                    lines.Add(loc.T("Split it, or give it to an employee or captain that does larger work."));
                    return lines;
                case SliceFitResultEnum.NoCandidate:
                    lines.Add(loc.T("None of the captains it may run on can take it. Give it to another captain or employee."));
                    break;
                default:
                    if (size.Length == 0) return new List<string> { loc.T("It has no estimate, so nobody knows whether it is too large. It can still be dispatched.") };
                    if (limit.Length == 0) return new List<string> { loc.T("Nobody set how large a task its employee does reliably. It can still be dispatched.") };
                    lines.Add(loc.T("No captain is known to be able to take it. It can still be dispatched."));
                    break;
            }

            // The first reason repeats the mark; the others name a captain and why it cannot.
            lines.AddRange(fit.Reasons.Skip(1));
            return lines;
        }

        /// <summary>
        /// What the check of a whole plan found, in one line.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="report">Report.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Summary(LocalizationService loc, PlanFitReport report)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(report);
            int total = report.Slices.Count;
            int blocked = report.Slices.Count(s => Blocks(s.Result));
            int unknown = report.Slices.Count(s => s.Result == SliceFitResultEnum.Unknown);
            if (blocked > 0) return loc.T(blocked == 1 ? "1 of {{total}} slices does not fit" : "{{count}} of {{total}} slices do not fit", LocalizationArgs.Of("count", loc.FormatNumber(blocked), "total", loc.FormatNumber(total)));
            if (!report.Fits) return loc.T("The plan has a problem");
            int noEstimate = report.Slices.Count(s => s.Result == SliceFitResultEnum.Unknown && s.Estimate == null);
            if (unknown > 0 && noEstimate == unknown)
                return loc.T("{count, plural, one {# slice has no estimate, so its size is not checked} other {# slices have no estimate, so their size is not checked}}", LocalizationArgs.Of("count", unknown));
            if (unknown > 0) return loc.T("{{count}} of {{total}} slices not checked for size", LocalizationArgs.Of("count", loc.FormatNumber(unknown), "total", loc.FormatNumber(total)));
            return loc.T(total == 1 ? "The slice fits" : "All {{total}} slices fit", LocalizationArgs.Of("total", loc.FormatNumber(total)));
        }

        /// <summary>
        /// How serious what the check of a whole plan found is.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <returns>Severity.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="report"/> is null.</exception>
        public static StatusSeverityEnum Severity(PlanFitReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            if (!report.Fits) return StatusSeverityEnum.Error;
            return report.Slices.Any(s => s.Result == SliceFitResultEnum.Unknown) ? StatusSeverityEnum.Warning : StatusSeverityEnum.Success;
        }

        /// <summary>
        /// The problems no fit mark shows, such as an employee that does not exist or a verifier that is also the builder.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <returns>Findings. Their message is the Admiral's.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="report"/> is null.</exception>
        public static List<PlanSliceFinding> OtherFindings(PlanFitReport report)
        {
            ArgumentNullException.ThrowIfNull(report);
            return report.Findings.Where(f => f.Code != PlanSliceFindingCodeEnum.TooLarge && f.Code != PlanSliceFindingCodeEnum.NoCandidate).ToList();
        }

        #endregion
    }
}
