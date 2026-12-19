namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A standing order with what a person reads beside it: its bounds, the wake that runs, and the latest outcomes.
    /// </summary>
    public class StandingOrderDetail
    {
        /// <summary>
        /// The order.
        /// </summary>
        public StandingOrder Order { get; set; } = new StandingOrder();

        /// <summary>
        /// Name of its employee.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// Its effective minimum interval in minutes.
        /// </summary>
        public int MinIntervalMinutes { get; set; } = 15;

        /// <summary>
        /// Its effective maximum interval in minutes.
        /// </summary>
        public int MaxIntervalMinutes { get; set; } = 1440;

        /// <summary>
        /// The wake that runs now, if any.
        /// </summary>
        public Wake? OpenWake { get; set; } = null;

        /// <summary>
        /// The latest ended wakes, newest first, at most ten: the strip of recent outcomes.
        /// </summary>
        [CollectionBound(10, Reason = "The ten latest ended wakes; the wake list pages the rest")]
        public List<Wake> RecentWakes { get; set; } = new List<Wake>();
    }
}
