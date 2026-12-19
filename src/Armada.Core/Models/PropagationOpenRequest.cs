namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Open the updates of the repositories that use what a release published (AG-8.16).
    /// </summary>
    public class PropagationOpenRequest
    {
        /// <summary>
        /// The release (rel_), which has shipped.
        /// </summary>
        public string? ReleaseId { get; set; } = null;

        /// <summary>
        /// The packages to update to its version, or empty for every package its repository publishes.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<string> Packages { get; set; } = new List<string>();
    }
}
