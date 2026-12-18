namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for a list of trials and shadow runs. Status filters by state (Running, Finished or Stopped).
    /// </summary>
    public class TrialEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Only trials of this employee.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Only trials or only shadow runs.
        /// </summary>
        public RetuneTrialKindEnum? Kind { get; set; } = null;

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
            string? value = queryGetter("kind");
            if (!String.IsNullOrEmpty(value)) Kind = Parse<RetuneTrialKindEnum>("kind", value);
        }

        /// <summary>
        /// The state the Status filter names, or null.
        /// </summary>
        /// <returns>The state.</returns>
        /// <exception cref="ArgumentException">The status is not a state of a trial.</exception>
        public RetuneTrialStateEnum? State()
        {
            return String.IsNullOrWhiteSpace(Status) ? null : Parse<RetuneTrialStateEnum>("status", Status);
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
