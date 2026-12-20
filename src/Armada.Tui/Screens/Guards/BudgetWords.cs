namespace Armada.Tui.Screens.Guards
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// Budgets in everyday words, the same as the dashboard's. Thread-safe (stateless).
    /// </summary>
    public static class BudgetWords
    {
        #region Public-Methods

        /// <summary>
        /// What a budget is for, in English.
        /// </summary>
        /// <param name="scope">Scope.</param>
        /// <returns>Text for the catalog.</returns>
        public static string Scope(BudgetScopeEnum scope)
        {
            switch (scope)
            {
                case BudgetScopeEnum.Employee: return "One employee";
                case BudgetScopeEnum.Subtree: return "An employee and its team";
                case BudgetScopeEnum.Lineage: return "One piece of work and what it started";
                default: return "Everything in this tenant";
            }
        }

        /// <summary>
        /// What a budget counts, in English.
        /// </summary>
        /// <param name="measure">Measure.</param>
        /// <returns>Text for the catalog.</returns>
        public static string Measure(BudgetMeasureEnum measure)
        {
            return measure == BudgetMeasureEnum.Tokens ? "Tokens" : measure == BudgetMeasureEnum.Cost ? "Cost in US dollars" : "Share of a login, in percent";
        }

        /// <summary>
        /// The time a budget covers, in English.
        /// </summary>
        /// <param name="period">Period.</param>
        /// <returns>Text for the catalog.</returns>
        public static string Period(BudgetPeriodEnum period)
        {
            switch (period)
            {
                case BudgetPeriodEnum.FiveHours: return "In five hours";
                case BudgetPeriodEnum.Day: return "In a day";
                case BudgetPeriodEnum.Week: return "In a week";
                case BudgetPeriodEnum.Month: return "In a month";
                default: return "In all";
            }
        }

        /// <summary>
        /// What happens when a budget is used up, in English.
        /// </summary>
        /// <param name="action">Action.</param>
        /// <returns>Text for the catalog.</returns>
        public static string Action(BudgetActionEnum action)
        {
            return action == BudgetActionEnum.Warn ? "Tell me, and go on" : "Freeze the work until I release it";
        }

        /// <summary>
        /// The periods a measure can have: a share of a login follows the vendor's own windows.
        /// </summary>
        /// <param name="measure">Measure.</param>
        /// <returns>Periods.</returns>
        public static IReadOnlyList<BudgetPeriodEnum> Periods(BudgetMeasureEnum measure)
        {
            return measure == BudgetMeasureEnum.Allowance
                ? new[] { BudgetPeriodEnum.FiveHours, BudgetPeriodEnum.Week }
                : new[] { BudgetPeriodEnum.Day, BudgetPeriodEnum.Week, BudgetPeriodEnum.Month, BudgetPeriodEnum.Total };
        }

        /// <summary>
        /// An amount in the unit of its measure.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="measure">Measure.</param>
        /// <param name="value">Amount.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Amount(LocalizationService loc, BudgetMeasureEnum measure, decimal value)
        {
            ArgumentNullException.ThrowIfNull(loc);
            CultureInfo culture = loc.Culture;
            if (measure == BudgetMeasureEnum.Cost) return "$" + value.ToString("#,0.00", culture);
            return value.ToString(measure == BudgetMeasureEnum.Allowance ? "0.#" : "#,0", culture) + (measure == BudgetMeasureEnum.Allowance ? "%" : "");
        }

        /// <summary>
        /// How much of a budget is used, "about" when it is an estimate, or that it is not known.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="budget">Budget.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Used(LocalizationService loc, Budget budget)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(budget);
            if (budget.Status?.Used == null) return loc.T("Not known yet");
            IDictionary<string, object?> values = LocalizationArgs.Of("used", Amount(loc, budget.Measure, budget.Status.Used.Value), "limit", Amount(loc, budget.Measure, budget.Status.Limit));
            return loc.T(budget.Status.Estimated ? "about {{used}} of {{limit}}" : "{{used}} of {{limit}}", values);
        }

        #endregion
    }
}
