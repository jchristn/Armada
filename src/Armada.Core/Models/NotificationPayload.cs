namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The JSON body Armada posts to a notification endpoint. It is signed in X-Armada-Signature like a trigger webhook:
    /// <c>t=&lt;unix seconds&gt;,v1=&lt;hex HMAC-SHA256 of "&lt;t&gt;.&lt;body&gt;" under the signing secret&gt;</c>.
    /// </summary>
    public class NotificationPayload
    {
        /// <summary>
        /// Delivery id (ndl_), the same in every attempt.
        /// </summary>
        public string Id { get; set; } = String.Empty;

        /// <summary>
        /// Event name.
        /// </summary>
        public string Event { get; set; } = String.Empty;

        /// <summary>
        /// Severity: Info, Warning or Critical.
        /// </summary>
        public string Severity { get; set; } = String.Empty;

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// What it is about, or null.
        /// </summary>
        public string? SubjectType { get; set; } = null;

        /// <summary>
        /// The id of what it is about, or null.
        /// </summary>
        public string? SubjectId { get; set; } = null;

        /// <summary>
        /// One line a person reads.
        /// </summary>
        public string Title { get; set; } = String.Empty;

        /// <summary>
        /// More detail, or null.
        /// </summary>
        public string? Detail { get; set; } = null;

        /// <summary>
        /// A path of the dashboard that opens the subject, or null.
        /// </summary>
        public string? Link { get; set; } = null;

        /// <summary>
        /// When it happened, UTC.
        /// </summary>
        public DateTime OccurredUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Whether a person sent it as a test.
        /// </summary>
        public bool Test { get; set; } = false;
    }
}
