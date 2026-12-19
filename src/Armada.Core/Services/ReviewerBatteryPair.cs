namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// One verifying employee on one captain in a reviewer battery.
    /// </summary>
    public class ReviewerBatteryPair
    {
        /// <summary>
        /// Employee.
        /// </summary>
        public Employee Reviewer { get; }

        /// <summary>
        /// Captain, or null when there is none.
        /// </summary>
        public Captain? Captain { get; }

        /// <summary>
        /// Why there is no captain, or null.
        /// </summary>
        public string? SkippedReason { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="reviewer">Employee.</param>
        /// <param name="captain">Captain, or null.</param>
        /// <param name="skippedReason">Why there is no captain, or null.</param>
        /// <exception cref="ArgumentNullException">reviewer is null.</exception>
        public ReviewerBatteryPair(Employee reviewer, Captain? captain, string? skippedReason)
        {
            Reviewer = reviewer ?? throw new ArgumentNullException(nameof(reviewer));
            Captain = captain;
            SkippedReason = skippedReason;
        }
    }
}
