namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for a list of escalations. Status is the state (EscalationStateEnum).
    /// </summary>
    public class EscalationEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Who it waits for or who answered, or null for all.
        /// </summary>
        public EscalationLevelEnum? Level { get; set; } = null;

        /// <summary>
        /// The employee that raised it or that it waits for, or null for all.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage, or null for all.
        /// </summary>
        public string? LineageId { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply the query string over the body.
        /// </summary>
        /// <param name="queryGetter">Reads a query string value.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        /// <exception cref="ArgumentException">Thrown for an unknown level.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("level");
            if (!String.IsNullOrEmpty(value)) Level = Parse<EscalationLevelEnum>("level", value);
            value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
            value = queryGetter("lineageId");
            if (!String.IsNullOrEmpty(value)) LineageId = value;
        }

        /// <summary>
        /// The filters.
        /// </summary>
        /// <returns>The criteria.</returns>
        /// <exception cref="ArgumentException">Thrown for an unknown status.</exception>
        public EscalationCriteria ToCriteria()
        {
            return new EscalationCriteria
            {
                State = String.IsNullOrWhiteSpace(Status) ? null : Parse<EscalationStateEnum>("status", Status),
                Level = Level,
                EmployeeId = Trimmed(EmployeeId),
                LineageId = Trimmed(LineageId),
                VoyageId = Trimmed(VoyageId),
                MissionId = Trimmed(MissionId)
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
