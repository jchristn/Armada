namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Something that happened, to be delivered to the notification endpoints that want it.
    /// </summary>
    public class NotificationOccurrence
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// Event name (<see cref="Armada.Core.Services.NotificationEventCatalog"/>).
        /// </summary>
        public string EventName { get; set; } = String.Empty;

        /// <summary>
        /// What it is about, for example mission, or null.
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
        /// Names the occurrence, so that it reaches each endpoint once. Defaults to the event and the subject.
        /// </summary>
        public string? DedupeKey { get; set; } = null;

        /// <summary>
        /// When it happened, UTC.
        /// </summary>
        public DateTime OccurredUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Trace context of what happened (W3C traceparent), or null for the context it is raised under.
        /// </summary>
        public string? TraceParent { get; set; } = null;
    }
}
