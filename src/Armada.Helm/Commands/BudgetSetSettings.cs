namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;

    /// <summary>
    /// Settings for <c>armada budget set</c>.
    /// </summary>
    public class BudgetSetSettings : OutputSettings
    {
        /// <summary>
        /// What the budget counts.
        /// </summary>
        [Description("What it counts: employee, subtree (an employee with everyone below it), lineage or tenant")]
        [CommandArgument(0, "<scope>")]
        public BudgetScopeEnum Scope { get; set; }

        /// <summary>
        /// Employee or lineage ID.
        /// </summary>
        [Description("Employee (emp_...) or lineage (lin_...) ID; leave it out for the tenant")]
        [CommandArgument(1, "[id]")]
        public string? Id { get; set; }

        /// <summary>
        /// Limit in tokens.
        /// </summary>
        [Description("Limit in tokens")]
        [CommandOption("--tokens <COUNT>")]
        public decimal? Tokens { get; set; }

        /// <summary>
        /// Limit in US dollars.
        /// </summary>
        [Description("Limit in US dollars; an estimate where the vendor reports no cost")]
        [CommandOption("--cost <DOLLARS>")]
        public decimal? Cost { get; set; }

        /// <summary>
        /// Limit in percent of a login's window.
        /// </summary>
        [Description("Limit in percent of a login's usage window; needs --login")]
        [CommandOption("--allowance <PERCENT>")]
        public decimal? Allowance { get; set; }

        /// <summary>
        /// The login whose window is followed.
        /// </summary>
        [Description("Runtime login (rlg_...) whose window --allowance follows")]
        [CommandOption("--login <ID>")]
        public string? Login { get; set; }

        /// <summary>
        /// When it starts again at zero.
        /// </summary>
        [Description("When it starts again at zero (UTC): day, week, month or total (never); with --allowance, fivehours or week")]
        [CommandOption("--period <PERIOD>")]
        public BudgetPeriodEnum? Period { get; set; }

        /// <summary>
        /// What happens when it is used up.
        /// </summary>
        [Description("When it is used up: warn (one notice) or freeze (the work waits until a person releases it)")]
        [CommandOption("--action <ACTION>")]
        public BudgetActionEnum? Action { get; set; }

        /// <summary>
        /// Why.
        /// </summary>
        [Description("Why, for the people who read it later")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <inheritdoc />
        public override ValidationResult Validate()
        {
            int limits = (Tokens != null ? 1 : 0) + (Cost != null ? 1 : 0) + (Allowance != null ? 1 : 0);
            if (limits != 1) return ValidationResult.Error("Give one limit: --tokens, --cost or --allowance.");
            if (Allowance != null && String.IsNullOrWhiteSpace(Login)) return ValidationResult.Error("--allowance needs --login, the runtime login whose window it follows. List them with: armada runtime-login list");
            if (Period == null) return ValidationResult.Error("Say when it starts again at zero: --period " + (Allowance != null ? "fivehours or week." : "day, week, month or total."));
            if (Action == null) return ValidationResult.Error("Say what happens when it is used up: --action warn or --action freeze.");
            return base.Validate();
        }
    }
}
