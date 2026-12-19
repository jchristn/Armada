namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters of message threads. Status filters by state.
    /// </summary>
    public class MessageThreadEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// An employee that takes part in it.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Let query string values replace those of the body.
        /// </summary>
        /// <param name="queryGetter">Reads a query string value.</param>
        /// <exception cref="ArgumentNullException">queryGetter is null.</exception>
        /// <exception cref="ArgumentException">A value is not one the filter knows.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
            value = queryGetter("lineageId");
            if (!String.IsNullOrEmpty(value)) LineageId = value;
        }

        /// <summary>
        /// The filters.
        /// </summary>
        /// <returns>Criteria.</returns>
        /// <exception cref="ArgumentException">A value is not one the filter knows.</exception>
        public MessageThreadCriteria ToCriteria()
        {
            return new MessageThreadCriteria
            {
                State = String.IsNullOrWhiteSpace(Status) ? null : Parse<MessageThreadStateEnum>("status", Status),
                EmployeeId = Trimmed(EmployeeId),
                LineageId = Trimmed(LineageId)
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
