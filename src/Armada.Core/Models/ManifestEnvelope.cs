namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The largest task an employee does reliably for a duty and a tier, in an organization manifest (AG-3.12).
    /// </summary>
    public class ManifestEnvelope
    {
        /// <summary>
        /// Duty, or null for every duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Captain tier, or null for every tier.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Most files changed.
        /// </summary>
        public int? MaxFiles { get; set; } = null;

        /// <summary>
        /// Most steps.
        /// </summary>
        public int? MaxSteps { get; set; } = null;

        /// <summary>
        /// Most context tokens.
        /// </summary>
        public int? MaxContextTokens { get; set; } = null;

        /// <summary>
        /// What the captain must offer.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Capabilities { get; set; } = new List<string>();

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
