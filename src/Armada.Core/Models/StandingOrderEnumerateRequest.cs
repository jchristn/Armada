namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for the list of standing orders. Status is the order's state (Draft, Active, Paused, Frozen).
    /// </summary>
    public class StandingOrderEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Only the orders of this employee.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Only orders with this action.
        /// </summary>
        public StandingOrderActionEnum? Action { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply the query string, whose values override the body.
        /// </summary>
        /// <param name="queryGetter">Reads one query string value.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        /// <exception cref="ArgumentException">A value is not one of its kind.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
            value = queryGetter("action");
            if (!String.IsNullOrEmpty(value)) Action = EnumFilter.Parse<StandingOrderActionEnum>("action", value);
        }

        /// <summary>
        /// The filters as criteria.
        /// </summary>
        /// <returns>The criteria.</returns>
        /// <exception cref="ArgumentException">Status is not a state.</exception>
        public StandingOrderCriteria ToCriteria()
        {
            return new StandingOrderCriteria
            {
                State = String.IsNullOrWhiteSpace(Status) ? null : EnumFilter.Parse<StandingOrderStateEnum>("status", Status),
                EmployeeId = EnumFilter.Trimmed(EmployeeId),
                Action = Action
            };
        }

        #endregion
    }
}
