namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for a list of freezes. Status filters by state.
    /// </summary>
    public class FreezeEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// What the freeze holds.
        /// </summary>
        public FreezeScopeEnum? Scope { get; set; } = null;

        /// <summary>
        /// The employee or lineage it is placed on.
        /// </summary>
        public string? ScopeId { get; set; } = null;

        /// <summary>
        /// Who placed it.
        /// </summary>
        public FreezePlacerEnum? PlacedBy { get; set; } = null;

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
            string? value;
            value = queryGetter("scope");
            if (!String.IsNullOrEmpty(value)) Scope = Parse<FreezeScopeEnum>("scope", value);
            value = queryGetter("scopeId");
            if (!String.IsNullOrEmpty(value)) ScopeId = value;
            value = queryGetter("placedBy");
            if (!String.IsNullOrEmpty(value)) PlacedBy = Parse<FreezePlacerEnum>("placedBy", value);
        }

        /// <summary>
        /// The filters, as the database reads them.
        /// </summary>
        /// <returns>The filters.</returns>
        /// <exception cref="ArgumentException">The status is not one the records have.</exception>
        public FreezeCriteria ToCriteria()
        {
            return new FreezeCriteria
            {
                State = String.IsNullOrWhiteSpace(Status) ? null : Parse<FreezeStateEnum>("status", Status),
                Scope = Scope,
                ScopeId = String.IsNullOrWhiteSpace(ScopeId) ? null : ScopeId.Trim(),
                PlacedBy = PlacedBy
            };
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
