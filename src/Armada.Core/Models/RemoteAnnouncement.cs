namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What an agent holding a peer credential announces of itself (AG-4.14): where its Agent Card is and how long the
    /// announcement lasts. Announcing again before it lapses renews it.
    /// </summary>
    public class RemoteAnnouncement
    {
        /// <summary>
        /// The base URL of the agent, under which its card is at /.well-known/agent-card.json.
        /// </summary>
        public string? CardUrl { get; set; } = null;

        /// <summary>
        /// How long the announcement lasts, in seconds, 60 to 604800.
        /// </summary>
        public int LifetimeSeconds { get; set; } = 3600;

        /// <summary>
        /// The duties it offers. A person or an executive decides when accepting it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum>? Duties { get; set; } = null;
    }
}
