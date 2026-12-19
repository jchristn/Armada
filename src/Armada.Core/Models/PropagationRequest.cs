namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A request to open the dependent updates of a release (AG-8.16).
    /// </summary>
    public class PropagationRequest
    {
        /// <summary>
        /// The shipped release (rel_).
        /// </summary>
        public string? ReleaseId { get; set; } = null;

        /// <summary>
        /// The packages that were published, by name. Left out, every package the vessel publishes.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "PropagationService refuses more")]
        public List<string>? Packages { get; set; } = null;
    }
}
