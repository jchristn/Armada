namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for the list of wakes. Status is the wake's state (Claimed, Running, Ended).
    /// </summary>
    public class WakeEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Only wakes with this outcome.
        /// </summary>
        public WakeOutcomeEnum? Outcome { get; set; } = null;

        /// <summary>
        /// Only wakes from this source.
        /// </summary>
        public WakeSourceEnum? Source { get; set; } = null;

        /// <summary>
        /// Only the wakes of this employee.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Only the wakes of this order.
        /// </summary>
        public string? StandingOrderId { get; set; } = null;

        /// <summary>
        /// Only the wakes of this lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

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
            string? value = queryGetter("outcome");
            if (!String.IsNullOrEmpty(value)) Outcome = EnumFilter.Parse<WakeOutcomeEnum>("outcome", value);
            value = queryGetter("source");
            if (!String.IsNullOrEmpty(value)) Source = EnumFilter.Parse<WakeSourceEnum>("source", value);
            value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
            value = queryGetter("standingOrderId");
            if (!String.IsNullOrEmpty(value)) StandingOrderId = value;
            value = queryGetter("lineageId");
            if (!String.IsNullOrEmpty(value)) LineageId = value;
        }

        /// <summary>
        /// The filters as criteria.
        /// </summary>
        /// <returns>The criteria.</returns>
        /// <exception cref="ArgumentException">Status is not a state.</exception>
        public WakeCriteria ToCriteria()
        {
            return new WakeCriteria
            {
                State = String.IsNullOrWhiteSpace(Status) ? null : EnumFilter.Parse<WakeStateEnum>("status", Status),
                Outcome = Outcome,
                Source = Source,
                EmployeeId = EnumFilter.Trimmed(EmployeeId),
                StandingOrderId = EnumFilter.Trimmed(StandingOrderId),
                LineageId = EnumFilter.Trimmed(LineageId)
            };
        }

        #endregion
    }
}
