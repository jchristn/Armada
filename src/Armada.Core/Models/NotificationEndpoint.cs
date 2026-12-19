namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A URL Armada posts notification events to (AG-5.11). Each request is signed with the endpoint's signing secret, which is
    /// kept in the vault and shown once, and is sent under the outbound address policy.
    /// </summary>
    public class NotificationEndpoint
    {
        #region Public-Members

        /// <summary>
        /// Most characters of a name.
        /// </summary>
        public const int MaxNameLength = 100;

        /// <summary>
        /// Most characters of a URL.
        /// </summary>
        public const int MaxUrlLength = 2048;

        /// <summary>
        /// Endpoint id (nep_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.NotificationEndpointIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// Name, unique in the tenant.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// The https or http URL requests go to.
        /// </summary>
        public string Url { get; set; } = String.Empty;

        /// <summary>
        /// The events it wants (see GET /api/v1/notification-endpoints/events).
        /// </summary>
        [CollectionBound(NotificationEndpointService.MaxEvents)]
        public List<string> Events { get; set; } = new List<string>();

        /// <summary>
        /// The least severe event it receives.
        /// </summary>
        public NotificationEventSeverityEnum MinSeverity { get; set; } = NotificationEventSeverityEnum.Info;

        /// <summary>
        /// The vault secret its requests are signed with (sec_). The value is shown once, when it is made.
        /// </summary>
        public string? SigningSecretId { get; set; } = null;

        /// <summary>
        /// A vault secret sent as the bearer credential of each request (sec_), or null. The Admiral reads it and keeps it.
        /// </summary>
        public string? CredentialSecretId { get; set; } = null;

        /// <summary>
        /// Seconds within which the same event about the same subject is not sent to it again.
        /// </summary>
        public int CooldownSeconds { get; set; } = 300;

        /// <summary>
        /// Whether it receives events.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// The person who made it.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// Creation time, UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update time, UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
