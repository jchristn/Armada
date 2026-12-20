namespace Armada.Tui.Screens.Kit
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The stage time inputs (1.7.0) shared by the pipeline stage, employee and captain forms (the dashboard's
    /// StageTimeFields): a first-response timeout in seconds, a stage budget in minutes and an overrun action. Blank
    /// inherits from the next level. The caller adds the three widgets to its own form.
    /// </summary>
    public class StageTimeInputs
    {
        #region Public-Members

        /// <summary>English label of the first-response field.</summary>
        public const string FirstResponseLabel = "First-response timeout (seconds)";

        /// <summary>English hint of the first-response field.</summary>
        public const string FirstResponseHint = "Seconds to wait for the first output before an attempt counts as a slow start. Blank inherits.";

        /// <summary>English label of the budget field.</summary>
        public const string BudgetLabel = "Stage budget (minutes)";

        /// <summary>English hint of the budget field.</summary>
        public const string BudgetHint = "Total minutes the stage may run across relaunches, not counting waits. Blank inherits.";

        /// <summary>English label of the overrun action field.</summary>
        public const string ActionLabel = "On overrun";

        /// <summary>English hint of the overrun action field.</summary>
        public const string ActionHint = "Reroute then tier up, warn only, or fail the stage. Blank inherits (server default: reroute, then tier up).";

        /// <summary>First-response timeout in seconds (blank inherits).</summary>
        public InputField FirstResponse { get; }

        /// <summary>Stage budget in minutes (blank inherits).</summary>
        public InputField Budget { get; }

        /// <summary>Overrun action (empty inherits).</summary>
        public SelectField<string> Action { get; }

        /// <summary>The first-response timeout in milliseconds, or null to inherit.</summary>
        public int? FirstResponseTimeoutMs
        {
            get
            {
                int? seconds = Parse(FirstResponse.Value);
                return seconds.HasValue ? seconds.Value * 1000 : null;
            }
        }

        /// <summary>The stage budget in minutes, or null to inherit.</summary>
        public int? StageBudgetMinutes
        {
            get { return Parse(Budget.Value); }
        }

        /// <summary>The overrun action, or null to inherit.</summary>
        public StageOverrunActionEnum? OverrunAction
        {
            get
            {
                string? value = Action.Value;
                if (String.IsNullOrEmpty(value)) return null;
                return Enum.TryParse<StageOverrunActionEnum>(value, true, out StageOverrunActionEnum parsed) ? parsed : null;
            }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Build the inputs from stored values.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="firstResponseTimeoutMs">Stored first-response timeout in milliseconds, or null.</param>
        /// <param name="stageBudgetMinutes">Stored stage budget in minutes, or null.</param>
        /// <param name="overrunAction">Stored overrun action, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when context is null.</exception>
        public StageTimeInputs(TuiContext context, int? firstResponseTimeoutMs, int? stageBudgetMinutes, StageOverrunActionEnum? overrunAction)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            FirstResponse = new InputField();
            FirstResponse.Value = firstResponseTimeoutMs.HasValue ? (firstResponseTimeoutMs.Value / 1000).ToString(CultureInfo.InvariantCulture) : "";
            FirstResponse.Placeholder = context.Loc.T("Inherit");
            FirstResponse.Validator = v => Range(v, StageTimeLimits.MinFirstResponseTimeoutMs / 1000, StageTimeLimits.MaxFirstResponseTimeoutMs / 1000);
            Budget = new InputField();
            Budget.Value = stageBudgetMinutes.HasValue ? stageBudgetMinutes.Value.ToString(CultureInfo.InvariantCulture) : "";
            Budget.Placeholder = context.Loc.T("Inherit");
            Budget.Validator = v => Range(v, StageTimeLimits.MinStageBudgetMinutes, StageTimeLimits.MaxStageBudgetMinutes);
            Action = new SelectField<string>();
            Action.ModalHost = context.Modals;
            Action.PickerTitle = context.Loc.T(ActionLabel);
            Action.Options = new List<SelectOption<string>>
            {
                new SelectOption<string>("", context.Loc.T("Inherit")),
                new SelectOption<string>(StageOverrunActionEnum.RerouteThenTierUp.ToString(), context.Loc.T(ActionText(StageOverrunActionEnum.RerouteThenTierUp))),
                new SelectOption<string>(StageOverrunActionEnum.WarnOnly.ToString(), context.Loc.T(ActionText(StageOverrunActionEnum.WarnOnly))),
                new SelectOption<string>(StageOverrunActionEnum.Fail.ToString(), context.Loc.T(ActionText(StageOverrunActionEnum.Fail)))
            };
            Action.SetValue(overrunAction.HasValue ? overrunAction.Value.ToString() : "");
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// English label of an overrun action (translate with the localizer).
        /// </summary>
        /// <param name="action">Action.</param>
        /// <returns>The label.</returns>
        public static string ActionText(StageOverrunActionEnum action)
        {
            switch (action)
            {
                case StageOverrunActionEnum.WarnOnly: return "Warn only";
                case StageOverrunActionEnum.Fail: return "Fail the stage";
                default: return "Reroute, then tier up";
            }
        }

        /// <summary>
        /// One translated line describing stored stage time values, or "Inherit" when none is set.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="firstResponseTimeoutMs">First-response timeout in milliseconds, or null.</param>
        /// <param name="stageBudgetMinutes">Stage budget in minutes, or null.</param>
        /// <param name="overrunAction">Overrun action, or null.</param>
        /// <returns>The line.</returns>
        /// <exception cref="ArgumentNullException">Thrown when loc is null.</exception>
        public static string Describe(LocalizationService loc, int? firstResponseTimeoutMs, int? stageBudgetMinutes, StageOverrunActionEnum? overrunAction)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            List<string> parts = new List<string>();
            if (firstResponseTimeoutMs.HasValue)
                parts.Add(loc.T("first response {{seconds}} s", new Dictionary<string, object?> { { "seconds", firstResponseTimeoutMs.Value / 1000 } }));
            if (stageBudgetMinutes.HasValue)
                parts.Add(loc.T("budget {{minutes}} min", new Dictionary<string, object?> { { "minutes", stageBudgetMinutes.Value } }));
            if (overrunAction.HasValue) parts.Add(loc.T(ActionText(overrunAction.Value)));
            return parts.Count == 0 ? loc.T("Inherit") : String.Join(", ", parts);
        }

        #endregion

        #region Private-Methods

        private static string? Range(string? value, int min, int max)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            if (!Int32.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) return "Enter a whole number.";
            if (n < min || n > max) return "The number is out of range.";
            return null;
        }

        private static int? Parse(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            return Int32.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : null;
        }

        #endregion
    }
}
