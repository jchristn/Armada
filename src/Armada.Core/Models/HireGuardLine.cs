namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One guard on a hire: its limit, what it counts now and whether the hire passes it.
    /// </summary>
    public class HireGuardLine
    {
        /// <summary>
        /// The guard.
        /// </summary>
        public GuardEnum Guard { get; set; } = GuardEnum.Headcount;

        /// <summary>
        /// Whether the guard is on.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// The limit in force.
        /// </summary>
        public long Limit { get; set; } = 0;

        /// <summary>
        /// What the guard counts, with the hire included.
        /// </summary>
        public long Used { get; set; } = 0;

        /// <summary>
        /// Whether the hire stays inside the limit.
        /// </summary>
        public bool Passes { get; set; } = true;

        /// <summary>
        /// What the guard does when the hire passes the limit.
        /// </summary>
        public GuardActionEnum Action { get; set; } = GuardActionEnum.Refuse;
    }
}
