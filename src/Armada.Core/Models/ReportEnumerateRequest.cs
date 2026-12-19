namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters of the report list.
    /// </summary>
    public class ReportEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Reports of this kind.
        /// </summary>
        public ReportKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Reports of this health.
        /// </summary>
        public ReportHealthEnum? Health { get; set; } = null;

        /// <summary>
        /// Reports filed by this employee (id or name).
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Reports filed below this employee (its subtree, not itself).
        /// </summary>
        public string? BelowEmployeeId { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply the query string over the body.
        /// </summary>
        /// <param name="queryGetter">Reads one query string value.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a kind or a health is not one.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("kind");
            if (!String.IsNullOrEmpty(value)) Kind = Parse<ReportKindEnum>("kind", value);
            value = queryGetter("health");
            if (!String.IsNullOrEmpty(value)) Health = Parse<ReportHealthEnum>("health", value);
            value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
            value = queryGetter("belowEmployeeId");
            if (!String.IsNullOrEmpty(value)) BelowEmployeeId = value;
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
