namespace Armada.Core.Services
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Budgets in words, and in the units of other records.
    /// </summary>
    public static class BudgetText
    {
        /// <summary>
        /// An amount with its unit: 1,200 tokens, $3.50 or 40%.
        /// </summary>
        /// <param name="measure">Measure.</param>
        /// <param name="amount">Amount.</param>
        /// <returns>The text.</returns>
        public static string Amount(BudgetMeasureEnum measure, decimal amount)
        {
            switch (measure)
            {
                case BudgetMeasureEnum.Cost: return "$" + amount.ToString(amount != 0 && Math.Abs(amount) < 0.01m ? "0.######" : "#,0.00", CultureInfo.InvariantCulture);
                case BudgetMeasureEnum.Allowance: return amount.ToString("0.##", CultureInfo.InvariantCulture) + "%";
                default: return amount.ToString("#,0", CultureInfo.InvariantCulture) + " tokens";
            }
        }

        /// <summary>
        /// What a period is called after an amount, such as "a month".
        /// </summary>
        /// <param name="period">Period.</param>
        /// <returns>The text.</returns>
        public static string Period(BudgetPeriodEnum period)
        {
            switch (period)
            {
                case BudgetPeriodEnum.FiveHours: return "in the five-hour window";
                case BudgetPeriodEnum.Day: return "a day";
                case BudgetPeriodEnum.Week: return "a week";
                case BudgetPeriodEnum.Month: return "a month";
                default: return "in all";
            }
        }

        /// <summary>
        /// A budget on one line: what it counts, how much is used and of what.
        /// </summary>
        /// <param name="budget">Budget, with its measurement when it has one.</param>
        /// <returns>The line.</returns>
        /// <exception cref="ArgumentNullException">budget is null.</exception>
        public static string Line(Budget budget)
        {
            ArgumentNullException.ThrowIfNull(budget);
            string used = budget.Status?.Used == null ? "use not known" : (budget.Status.Estimated ? "about " : "") + Amount(budget.Measure, budget.Status.Used.Value) + " used";
            return budget.Scope + (budget.ScopeId == null ? "" : " " + budget.ScopeId) + ": " + Amount(budget.Measure, budget.Limit) + (budget.LoginId == null ? "" : " of login " + budget.LoginId) + " " + Period(budget.Period) + ", " + used;
        }

        /// <summary>
        /// What a budget that is used up says.
        /// </summary>
        /// <param name="budget">Budget.</param>
        /// <param name="status">Its measurement.</param>
        /// <returns>One or two sentences.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static string Describe(Budget budget, BudgetStatus status)
        {
            ArgumentNullException.ThrowIfNull(budget);
            ArgumentNullException.ThrowIfNull(status);
            string scope = budget.Scope == BudgetScopeEnum.Tenant ? "The tenant" : budget.Scope == BudgetScopeEnum.Subtree ? "The team of " + budget.ScopeId : (budget.Scope == BudgetScopeEnum.Lineage ? "Lineage " : "Employee ") + budget.ScopeId;
            return scope + " used " + (status.Estimated ? "an estimated " : "") + Amount(budget.Measure, status.Used ?? 0) + (budget.Measure == BudgetMeasureEnum.Allowance ? " of login " + budget.LoginId + "'s window" : "")
                + " and its budget is " + Amount(budget.Measure, status.Limit) + " " + Period(budget.Period) + ".";
        }

        /// <summary>
        /// The freeze scope that holds what a budget counts.
        /// </summary>
        /// <param name="scope">Budget scope.</param>
        /// <returns>The freeze scope.</returns>
        public static FreezeScopeEnum FreezeScopeOf(BudgetScopeEnum scope)
        {
            switch (scope)
            {
                case BudgetScopeEnum.Employee: return FreezeScopeEnum.Employee;
                case BudgetScopeEnum.Subtree: return FreezeScopeEnum.Subtree;
                case BudgetScopeEnum.Lineage: return FreezeScopeEnum.Lineage;
                default: return FreezeScopeEnum.Tenant;
            }
        }

        // A guard event counts in whole numbers: tokens, US cents or percent.
        internal static long ToGuardUnits(BudgetMeasureEnum measure, decimal amount)
        {
            return (long)Math.Floor(measure == BudgetMeasureEnum.Cost ? amount * 100 : amount);
        }
    }
}
