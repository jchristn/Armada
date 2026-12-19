namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for a list of guard trips.
    /// </summary>
    public class GuardEventEnumerateRequest : EnumerationQuery
    {
        /// <summary>
        /// Only the trips of this guard.
        /// </summary>
        public GuardEnum? Guard { get; set; } = null;

        /// <summary>
        /// Only the trips about this employee.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Only the trips in this lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Only the trips in the lineages under this root.
        /// </summary>
        public string? RootLineageId { get; set; } = null;

        /// <summary>
        /// Only the trip that placed this freeze.
        /// </summary>
        public string? FreezeId { get; set; } = null;

        /// <summary>
        /// Apply the filters of a query string over the ones in the body.
        /// </summary>
        /// <param name="queryGetter">Reads one value of the query string.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="queryGetter"/> is null.</exception>
        /// <exception cref="ArgumentException">No guard has the name.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("guard");
            if (!String.IsNullOrEmpty(value))
                Guard = EnumNames.TryParse(value.Trim(), true, out GuardEnum guard) ? guard : throw new ArgumentException("guard must be one of " + String.Join(", ", Enum.GetNames<GuardEnum>()) + ".");
            EmployeeId = Over(queryGetter("employeeId"), EmployeeId);
            LineageId = Over(queryGetter("lineageId"), LineageId);
            RootLineageId = Over(queryGetter("rootLineageId"), RootLineageId);
            FreezeId = Over(queryGetter("freezeId"), FreezeId);
        }

        /// <summary>
        /// The filters, as the database reads them.
        /// </summary>
        /// <returns>The filters.</returns>
        public GuardEventCriteria ToCriteria()
        {
            return new GuardEventCriteria { Guard = Guard, EmployeeId = Over(EmployeeId, null), LineageId = Over(LineageId, null), RootLineageId = Over(RootLineageId, null), FreezeId = Over(FreezeId, null) };
        }

        private static string? Over(string? value, string? otherwise)
        {
            return String.IsNullOrWhiteSpace(value) ? otherwise : value.Trim();
        }
    }
}
