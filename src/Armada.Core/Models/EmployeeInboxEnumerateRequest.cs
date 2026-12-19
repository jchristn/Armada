namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters of an employee's inbox. Open items, urgent first and then oldest first, unless a state is asked for.
    /// </summary>
    public class EmployeeInboxEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Items in this state; null lists the open ones (Pending and Delivered).
        /// </summary>
        public InboxItemStateEnum? State { get; set; } = null;

        /// <summary>
        /// Items of this kind.
        /// </summary>
        public InboxItemKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Items of this urgency.
        /// </summary>
        public InboxUrgencyEnum? Urgency { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply the query string over the body.
        /// </summary>
        /// <param name="queryGetter">Reads one query string value.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a state, kind or urgency is not one.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("state");
            if (!String.IsNullOrEmpty(value)) State = Parse<InboxItemStateEnum>("state", value);
            value = queryGetter("kind");
            if (!String.IsNullOrEmpty(value)) Kind = Parse<InboxItemKindEnum>("kind", value);
            value = queryGetter("urgency");
            if (!String.IsNullOrEmpty(value)) Urgency = Parse<InboxUrgencyEnum>("urgency", value);
        }

        /// <summary>
        /// The criteria these filters make.
        /// </summary>
        /// <returns>The criteria.</returns>
        public EmployeeInboxCriteria ToCriteria()
        {
            return new EmployeeInboxCriteria { OpenOnly = !State.HasValue, State = State, Kind = Kind, Urgency = Urgency };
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
