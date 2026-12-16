namespace Armada.Onboarding.Models
{
    using System;

    /// <summary>
    /// Deletion state of an account.
    /// </summary>
    public class DeletionStatus
    {
        /// <summary>
        /// A request exists.
        /// </summary>
        public bool Requested { get; set; } = false;

        /// <summary>
        /// Request time.
        /// </summary>
        public DateTime? RequestedUtc { get; set; } = null;

        /// <summary>
        /// Purge time.
        /// </summary>
        public DateTime? PurgeAfterUtc { get; set; } = null;

        /// <summary>
        /// Cancelled.
        /// </summary>
        public bool Cancelled { get; set; } = false;

        /// <summary>
        /// Purged.
        /// </summary>
        public bool Completed { get; set; } = false;
    }
}
