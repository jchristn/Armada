namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What one slice of an Architect's plan touches, for the disjointness check (R17-5.11).
    /// </summary>
    public sealed class SliceFootprint
    {
        #region Public-Members

        /// <summary>Identifier of the slice (its root Worker mission).</summary>
        public string Key { get; set; } = "";

        /// <summary>Zero-based index of the slice in the plan.</summary>
        public int PlanIndex { get; set; } = 0;

        /// <summary>Paths the slice may change (repository-relative, globs allowed).</summary>
        [CollectionBound(256, Reason = "Paths a plan slice names")]
        public List<string> OwnedPaths { get; set; } = new List<string>();

        /// <summary>Paths the slice reads but does not change.</summary>
        [CollectionBound(256, Reason = "Paths a plan slice names")]
        public List<string> ReadsPaths { get; set; } = new List<string>();

        /// <summary>Keys of the slices this one depends on, directly or through its parents.</summary>
        [CollectionBound(16, Reason = "Plan depth limit")]
        public HashSet<string> Ancestors { get; set; } = new HashSet<string>();

        #endregion
    }
}
