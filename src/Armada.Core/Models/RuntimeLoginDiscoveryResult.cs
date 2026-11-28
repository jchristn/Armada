namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Login locations found on a host that Armada does not track yet, ready to adopt. Not thread safe.
    /// </summary>
    public class RuntimeLoginDiscoveryResult
    {
        /// <summary>
        /// Harbor that was inspected, or null for the Admiral host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Candidates, at most <see cref="CollectionLimits.MaxConfigItems"/>.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<RuntimeLoginCandidate> Candidates { get; set; } = new List<RuntimeLoginCandidate>();

        /// <summary>
        /// When discovery ran (UTC).
        /// </summary>
        public DateTime DiscoveredUtc { get; set; } = DateTime.UtcNow;
    }
}
