namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The guard settings: what the server sets, and what people set over it in the tenant.
    /// </summary>
    public class GuardTable
    {
        /// <summary>
        /// The guards, with the server's limits.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One row for each guard")]
        public List<GuardExplanation> Server { get; set; } = new List<GuardExplanation>();

        /// <summary>
        /// The limits set for the tenant and for teams in it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "Set by people, one per guard and team")]
        public List<GuardLimit> Set { get; set; } = new List<GuardLimit>();

        /// <summary>
        /// Whether the tenant may only be stricter than the server, as on a hosted server.
        /// </summary>
        public bool StricterOnly { get; set; } = false;
    }
}
