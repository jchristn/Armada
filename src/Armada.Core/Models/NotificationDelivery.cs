namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// One event sent, or to be sent, to one notification endpoint (ndl_).
    /// </summary>
    public class NotificationDelivery
    {
        /// <summary>
        /// Delivery id (ndl_). Sent as X-Armada-Delivery, so a receiver can drop a repeat.
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.NotificationDeliveryIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// Endpoint id.
        /// </summary>
        public string EndpointId { get; set; } = String.Empty;

        /// <summary>
        /// Event name.
        /// </summary>
        public string EventName { get; set; } = String.Empty;

        /// <summary>
        /// Severity.
        /// </summary>
        public NotificationEventSeverityEnum Severity { get; set; } = NotificationEventSeverityEnum.Info;

        /// <summary>
        /// What the event is about, for example mission, or null.
        /// </summary>
        public string? SubjectType { get; set; } = null;

        /// <summary>
        /// The id of what the event is about, or null.
        /// </summary>
        public string? SubjectId { get; set; } = null;

        /// <summary>
        /// Names the occurrence, so that it is delivered to an endpoint once.
        /// </summary>
        public string DedupeKey { get; set; } = String.Empty;

        /// <summary>
        /// The JSON body sent.
        /// </summary>
        public string Payload { get; set; } = String.Empty;

        /// <summary>
        /// Where it is.
        /// </summary>
        public NotificationDeliveryStateEnum State { get; set; } = NotificationDeliveryStateEnum.Pending;

        /// <summary>
        /// Attempts made.
        /// </summary>
        public int Attempts { get; set; } = 0;

        /// <summary>
        /// When the next attempt is due, UTC, or null.
        /// </summary>
        public DateTime? NextAttemptUtc { get; set; } = null;

        /// <summary>
        /// HTTP status of the last attempt, or null.
        /// </summary>
        public int? StatusCode { get; set; } = null;

        /// <summary>
        /// Why the last attempt failed, or null.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// Whether a person sent it as a test.
        /// </summary>
        public bool IsTest { get; set; } = false;

        /// <summary>
        /// Creation time, UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the endpoint accepted it, UTC, or null.
        /// </summary>
        public DateTime? DeliveredUtc { get; set; } = null;

        /// <summary>
        /// Last update time, UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Trace context it is sent under (W3C traceparent), or null.
        /// </summary>
        [JsonIgnore]
        public string? TraceParent { get; set; } = null;
    }
}
