namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for a list of budgets.
    /// </summary>
    public class BudgetEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// What the budget counts.
        /// </summary>
        public BudgetScopeEnum? Scope { get; set; } = null;

        /// <summary>
        /// The employee or lineage it is set on.
        /// </summary>
        public string? ScopeId { get; set; } = null;

        /// <summary>
        /// What it counts in.
        /// </summary>
        public BudgetMeasureEnum? Measure { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply the filters of a query string over the ones in the body.
        /// </summary>
        /// <param name="queryGetter">Reads one value of the query string.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="queryGetter"/> is null.</exception>
        /// <exception cref="ArgumentException">A value is not one the filter knows.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("scope");
            if (!String.IsNullOrEmpty(value)) Scope = Parse<BudgetScopeEnum>("scope", value);
            value = queryGetter("scopeId");
            if (!String.IsNullOrEmpty(value)) ScopeId = value.Trim();
            value = queryGetter("measure");
            if (!String.IsNullOrEmpty(value)) Measure = Parse<BudgetMeasureEnum>("measure", value);
        }

        #endregion

        #region Private-Methods

        private static T Parse<T>(string name, string value) where T : struct, Enum
        {
            return EnumNames.TryParse(value.Trim(), true, out T parsed) ? parsed
                : throw new ArgumentException(name + " must be one of " + String.Join(", ", Enum.GetNames<T>()) + ".");
        }

        #endregion
    }
}
