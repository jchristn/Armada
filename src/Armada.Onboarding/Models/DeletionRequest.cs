namespace Armada.Onboarding.Models
{
    using System;

    /// <summary>
    /// A request to delete an account and purge its tenant.
    /// </summary>
    public class DeletionRequest
    {
        /// <summary>
        /// Identifier (del_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Account id.
        /// </summary>
        public string AccountId { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Email of the requester.
        /// </summary>
        public string RequestedBy { get; set; } = "";

        /// <summary>
        /// Request time.
        /// </summary>
        public DateTime RequestedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Purge time.
        /// </summary>
        public DateTime PurgeAfterUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Cancelled during the grace period.
        /// </summary>
        public bool Cancelled { get; set; } = false;

        /// <summary>
        /// Cancel time.
        /// </summary>
        public DateTime? CancelledUtc { get; set; } = null;

        /// <summary>
        /// Purge done.
        /// </summary>
        public bool Completed { get; set; } = false;

        /// <summary>
        /// Purge time.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>
        /// Purge receipt from the Admiral (JSON text).
        /// </summary>
        public string? Receipt { get; set; } = null;

        /// <summary>
        /// Purge attempts.
        /// </summary>
        public int Attempts { get; set; } = 0;

        /// <summary>
        /// Last purge error.
        /// </summary>
        public string? LastError { get; set; } = null;
    }
}
