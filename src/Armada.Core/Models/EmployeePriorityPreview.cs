namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// How many captains each captain priority of an employee matches now, how many are eligible and how many are free, by
    /// the rules dispatch uses. Reading it changes nothing.
    /// </summary>
    public class EmployeePriorityPreview
    {
        #region Public-Members

        /// <summary>
        /// Employee the rows belong to, or null when the request named none.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Name of the employee, or null when the request named none.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// Duty the captains were checked for.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.Build;

        /// <summary>
        /// Whether the rows came with the request.
        /// </summary>
        public bool Unsaved { get; set; } = false;

        /// <summary>
        /// Availability policy used.
        /// </summary>
        public EmployeePriorityAvailabilityEnum PriorityAvailability { get; set; } = EmployeePriorityAvailabilityEnum.FallThrough;

        /// <summary>
        /// Exhaustion policy used.
        /// </summary>
        public EmployeePriorityExhaustionEnum PriorityExhaustion { get; set; } = EmployeePriorityExhaustionEnum.Wait;

        /// <summary>
        /// Whether a captain outside every row may still take the work.
        /// </summary>
        public bool GeneralFallback { get; set; } = false;

        /// <summary>
        /// Index of the row dispatch would draw from now, or null when none has a free captain.
        /// </summary>
        public int? SelectedIndex { get; set; } = null;

        /// <summary>
        /// Captains in the caller's scope. Minimum 0.
        /// </summary>
        public int CaptainCount
        {
            get => _CaptainCount;
            set => _CaptainCount = Math.Max(0, value);
        }

        /// <summary>
        /// When the captains were counted (UTC).
        /// </summary>
        public DateTime EvaluatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// One entry for each priority, in order.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeePriorityMatch> Priorities { get; set; } = new List<EmployeePriorityMatch>();

        #endregion

        #region Private-Members

        private int _CaptainCount = 0;

        #endregion
    }
}
