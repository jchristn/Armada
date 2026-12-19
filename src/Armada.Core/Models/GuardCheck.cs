namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// An act that a guard is asked about.
    /// </summary>
    public class GuardCheck
    {
        /// <summary>
        /// The guard.
        /// </summary>
        public GuardEnum Guard { get; set; } = GuardEnum.HopLimit;

        /// <summary>
        /// Which of the guard's limits, or null for the main one.
        /// </summary>
        public string? Setting { get; set; } = null;

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The employee that acts, or null for a peer.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The lineage it acts in, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The count, with the act itself.
        /// </summary>
        public long Used { get; set; } = 0;

        /// <summary>
        /// What the act is about: a thread, a finding, a peer. Null when the guard needs none.
        /// </summary>
        public string? Subject { get; set; } = null;

        /// <summary>
        /// The other employee of the pair, or null.
        /// </summary>
        public string? OtherEmployeeId { get; set; } = null;

        /// <summary>
        /// The message thread to hold, or null.
        /// </summary>
        public string? ThreadId { get; set; } = null;

        /// <summary>
        /// A stricter limit set on the subject itself, such as a peer's own rate, or null.
        /// </summary>
        public long? OwnLimit { get; set; } = null;

        /// <summary>
        /// What happened in a sentence, or null for the guard's own words.
        /// </summary>
        public string? Detail { get; set; } = null;

        /// <summary>
        /// Trip whatever the count is, when the guard is on: the act breaks its rule in another way, such as a consult that asks
        /// an employee who already waits in the same chain.
        /// </summary>
        public bool Always { get; set; } = false;

        /// <summary>
        /// Record the trip only when this guard did not trip for the employee since this time (UTC). A refusal repeated in one window is
        /// one trip. Null records each.
        /// </summary>
        public DateTime? OncePerSinceUtc { get; set; } = null;
    }
}
