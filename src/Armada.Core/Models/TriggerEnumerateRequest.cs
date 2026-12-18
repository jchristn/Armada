namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters of a list of triggers, or of their fires.
    /// </summary>
    public class TriggerEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Only triggers, or fires of triggers, of this kind.
        /// </summary>
        public TriggerKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Only triggers that run as this employee.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Only triggers that are on (true) or off (false).
        /// </summary>
        public bool? Enabled { get; set; } = null;

        /// <summary>
        /// Only fires of this trigger.
        /// </summary>
        public string? TriggerId { get; set; } = null;

        /// <summary>
        /// Only fires received this way.
        /// </summary>
        public TriggerFireOutcomeEnum? Outcome { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply the paging and the filters of the query string over the body.
        /// </summary>
        /// <param name="queryGetter">Reads a query string value.</param>
        /// <exception cref="ArgumentNullException">The reader is null.</exception>
        /// <exception cref="ArgumentException">A filter value is not valid.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("kind");
            if (!String.IsNullOrEmpty(value)) Kind = Parse<TriggerKindEnum>("kind", value);
            value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
            value = queryGetter("enabled");
            if (!String.IsNullOrEmpty(value)) Enabled = Boolean.TryParse(value, out bool on) ? on : throw new ArgumentException("enabled must be true or false.");
            value = queryGetter("triggerId");
            if (!String.IsNullOrEmpty(value)) TriggerId = value;
            value = queryGetter("outcome");
            if (!String.IsNullOrEmpty(value)) Outcome = Parse<TriggerFireOutcomeEnum>("outcome", value);
        }

        /// <summary>
        /// The filters as criteria.
        /// </summary>
        /// <returns>The criteria.</returns>
        /// <exception cref="ArgumentException">Status is not an outcome.</exception>
        public TriggerCriteria ToCriteria()
        {
            return new TriggerCriteria
            {
                Kind = Kind,
                EmployeeId = Trimmed(EmployeeId),
                Enabled = Enabled,
                TriggerId = Trimmed(TriggerId),
                Outcome = Outcome ?? (String.IsNullOrWhiteSpace(Status) ? null : Parse<TriggerFireOutcomeEnum>("status", Status))
            };
        }

        #endregion

        #region Private-Methods

        private static string? Trimmed(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static T Parse<T>(string name, string value) where T : struct, Enum
        {
            return EnumNames.TryParse(value.Trim(), true, out T parsed) ? parsed
                : throw new ArgumentException(name + " must be one of " + String.Join(", ", Enum.GetNames<T>()) + ".");
        }

        #endregion
    }
}
