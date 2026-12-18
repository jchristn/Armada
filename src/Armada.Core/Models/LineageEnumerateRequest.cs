namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for a list of lineages. Status filters by state.
    /// </summary>
    public class LineageEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// What started the work.
        /// </summary>
        public LineageRootKindEnum? RootKind { get; set; } = null;

        /// <summary>
        /// The record that started it, for example an objective.
        /// </summary>
        public string? RootReference { get; set; } = null;

        /// <summary>
        /// The executive that the work runs under.
        /// </summary>
        public string? RootEmployeeId { get; set; } = null;

        /// <summary>
        /// Only the lineages under this root.
        /// </summary>
        public string? RootLineageId { get; set; } = null;

        /// <summary>
        /// Only the lineages that this one opened.
        /// </summary>
        public string? CausedByLineageId { get; set; } = null;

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
            value = queryGetter("rootKind");
            if (!String.IsNullOrEmpty(value)) RootKind = Parse<LineageRootKindEnum>("rootKind", value);
            value = queryGetter("rootReference");
            if (!String.IsNullOrEmpty(value)) RootReference = value;
            value = queryGetter("rootEmployeeId");
            if (!String.IsNullOrEmpty(value)) RootEmployeeId = value;
            value = queryGetter("rootLineageId");
            if (!String.IsNullOrEmpty(value)) RootLineageId = value;
            value = queryGetter("causedByLineageId");
            if (!String.IsNullOrEmpty(value)) CausedByLineageId = value;
        }

        /// <summary>
        /// The filters, as the database reads them.
        /// </summary>
        /// <returns>The filters.</returns>
        /// <exception cref="ArgumentException">The status is not one the records have.</exception>
        public LineageCriteria ToCriteria()
        {
            return new LineageCriteria
            {
                State = String.IsNullOrWhiteSpace(Status) ? null : Parse<LineageStateEnum>("status", Status),
                RootKind = RootKind,
                RootReference = String.IsNullOrWhiteSpace(RootReference) ? null : RootReference.Trim(),
                RootEmployeeId = String.IsNullOrWhiteSpace(RootEmployeeId) ? null : RootEmployeeId.Trim(),
                RootLineageId = String.IsNullOrWhiteSpace(RootLineageId) ? null : RootLineageId.Trim(),
                CausedByLineageId = String.IsNullOrWhiteSpace(CausedByLineageId) ? null : CausedByLineageId.Trim()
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
