namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Set a budget. A budget with the same scope, measure, login, period and action is changed; otherwise one is created.
    /// </summary>
    public class BudgetRequest
    {
        /// <summary>
        /// What it counts. Required.
        /// </summary>
        public BudgetScopeEnum? Scope { get; set; } = null;

        /// <summary>
        /// Employee or lineage. A lineage counts with everything under its root. Leave it out for the tenant.
        /// </summary>
        public string? ScopeId { get; set; } = null;

        /// <summary>
        /// What it counts in. Required.
        /// </summary>
        public BudgetMeasureEnum? Measure { get; set; } = null;

        /// <summary>
        /// Runtime login (rlg_). Required for the measure Allowance, and refused for the others.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// When it starts again at zero. Required. Allowance takes FiveHours or Week; the others take Day, Week, Month or Total.
        /// </summary>
        public BudgetPeriodEnum? Period { get; set; } = null;

        /// <summary>
        /// Whole tokens, US dollars, or percent of the login's window up to 100. Required. Armada suggests no figure.
        /// </summary>
        public decimal? Limit { get; set; } = null;

        /// <summary>
        /// What happens when it is used up. Required.
        /// </summary>
        public BudgetActionEnum? Action { get; set; } = null;

        /// <summary>
        /// Why, at most 500 characters.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
