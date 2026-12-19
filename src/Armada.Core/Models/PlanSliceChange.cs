namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A change to one slice of a plan that has not started.
    /// </summary>
    public class PlanSliceChange
    {
        /// <summary>
        /// Number of the slice, from 1.
        /// </summary>
        public int Slice { get; set; } = 0;

        /// <summary>
        /// New title, or null to keep it.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// New description of the work, or null to keep it.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// New list of owned paths, or null to keep it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? OwnedPaths { get; set; } = null;

        /// <summary>
        /// New list of paths the slice reads, or null to keep it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? ReadsPaths { get; set; } = null;
    }
}
