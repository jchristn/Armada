namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One attempt to deliver an A2A push notification (AG-4.11).
    /// </summary>
    public class A2APushDelivery
    {
        #region Public-Members

        /// <summary>
        /// Row id (apd_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.A2APushDeliveryIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The agent: the tenant id and the employee's handle, joined by a slash.
        /// </summary>
        public string AgentId { get; set; } = String.Empty;

        /// <summary>
        /// The task id the A2A caller uses.
        /// </summary>
        public string ProtocolTaskId { get; set; } = String.Empty;

        /// <summary>
        /// The configuration delivered to.
        /// </summary>
        public string ConfigId { get; set; } = String.Empty;

        /// <summary>
        /// The delivery's id, the same on every attempt (X-A2A-Notification-Id).
        /// </summary>
        public string DeliveryId { get; set; } = String.Empty;

        /// <summary>
        /// Attempt number, from one.
        /// </summary>
        public int Attempt { get; set; } = 1;

        /// <summary>
        /// Whether the webhook accepted it.
        /// </summary>
        public bool Succeeded { get; set; } = false;

        /// <summary>
        /// HTTP status the webhook answered, or null when it did not answer.
        /// </summary>
        public int? StatusCode { get; set; } = null;

        /// <summary>
        /// Why it failed, or null.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// Whether another attempt follows.
        /// </summary>
        public bool WillRetry { get; set; } = false;

        /// <summary>
        /// How long the attempt took, in milliseconds.
        /// </summary>
        public int DurationMs { get; set; } = 0;

        /// <summary>
        /// When it was made.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
