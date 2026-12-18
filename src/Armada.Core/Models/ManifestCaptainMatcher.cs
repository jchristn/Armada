namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// One row of captain priorities or of the ladder in a manifest. Every field that is set must match.
    /// </summary>
    public class ManifestCaptainMatcher
    {
        /// <summary>
        /// Name or id of a captain.
        /// </summary>
        public string? Captain { get; set; } = null;

        /// <summary>
        /// Name or id of a runtime login.
        /// </summary>
        public string? Login { get; set; } = null;

        /// <summary>
        /// Runtime.
        /// </summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>
        /// Model.
        /// </summary>
        public string? Model { get; set; } = null;

        /// <summary>
        /// Model endpoint.
        /// </summary>
        public string? Endpoint { get; set; } = null;

        /// <summary>
        /// Lowest tier.
        /// </summary>
        public CaptainTierEnum? MinimumTier { get; set; } = null;
    }
}
