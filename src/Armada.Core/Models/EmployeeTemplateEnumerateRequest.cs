namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for the list of employee templates. The built-in templates come first.
    /// </summary>
    public class EmployeeTemplateEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Only templates from this source.
        /// </summary>
        public EmployeeTemplateSourceEnum? Source { get; set; } = null;

        /// <summary>
        /// Only templates that hold this duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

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
            string? value = queryGetter("source");
            if (!String.IsNullOrEmpty(value)) Source = Parse<EmployeeTemplateSourceEnum>("source", value);
            value = queryGetter("duty");
            if (!String.IsNullOrEmpty(value)) Duty = Parse<DutyEnum>("duty", value);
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
