namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A new notification endpoint, or the parts of one to change. Null leaves a part as it is.
    /// </summary>
    public class NotificationEndpointRequest
    {
        /// <summary>
        /// Name, unique in the tenant.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// URL. It must pass the outbound address policy.
        /// </summary>
        public string? Url { get; set; } = null;

        /// <summary>
        /// Events it wants; "*" for all.
        /// </summary>
        [CollectionBound(NotificationEndpointService.MaxEvents)]
        public List<string>? Events { get; set; } = null;

        /// <summary>
        /// Least severe event it receives.
        /// </summary>
        public NotificationEventSeverityEnum? MinSeverity { get; set; } = null;

        /// <summary>
        /// A vault secret (id or name) sent as the bearer credential of each request; an empty string removes it.
        /// </summary>
        public string? CredentialSecret { get; set; } = null;

        /// <summary>
        /// Cooldown in seconds, 0 to 86,400.
        /// </summary>
        public int? CooldownSeconds { get; set; } = null;

        /// <summary>
        /// Whether it receives events.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// On an update: replace the signing secret. The new value is returned once.
        /// </summary>
        public bool RotateSecret { get; set; } = false;
    }
}
