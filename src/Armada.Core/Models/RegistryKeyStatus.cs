namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// How one registry key stands (AG-8.9): when it expires and what that would stop. It names the secret and never holds its value.
    /// </summary>
    public class RegistryKeyStatus
    {
        /// <summary>
        /// The secret (<c>sec_</c>).
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// Name of the secret, or null when it was deleted.
        /// </summary>
        public string? SecretName { get; set; } = null;

        /// <summary>
        /// When the key expires. The date on the secret counts before the one on the registry.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// When the value was set, which says how long its life is.
        /// </summary>
        public DateTime IssuedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// How close the expiry is.
        /// </summary>
        public RegistryKeyWindowEnum Window { get; set; } = RegistryKeyWindowEnum.None;

        /// <summary>
        /// What the registry said about the key the last time it was used.
        /// </summary>
        public RegistryKeyStateEnum State { get; set; } = RegistryKeyStateEnum.Unknown;

        /// <summary>
        /// Why it is suspect.
        /// </summary>
        public string? SuspectReason { get; set; } = null;

        /// <summary>
        /// Page where a person makes a new key, or null.
        /// </summary>
        public string? KeyPageUrl { get; set; } = null;

        /// <summary>
        /// The chat connection (chc_ prefix) whose client secret this is, or null for the key of a registry.
        /// </summary>
        public string? ChatConnectionId { get; set; } = null;

        /// <summary>
        /// Every registry that uses this key.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<string> RegistryIds { get; set; } = new List<string>();

        /// <summary>
        /// The releases under way that need it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<string> BlockedReleaseIds { get; set; } = new List<string>();
    }
}
