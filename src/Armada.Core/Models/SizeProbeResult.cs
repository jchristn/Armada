namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What the size probe measured for an Architect mission before it planned (R17-5.1), and the slice cap that applies
    /// (R17-5.2). Stored in <c>mission_size_probes</c> (migration 153); measured once per Architect mission, so a relaunch
    /// or output repair plans against the same numbers.
    /// </summary>
    public sealed class SizeProbeResult
    {
        #region Public-Members

        /// <summary>The Architect mission.</summary>
        public string MissionId { get; set; } = "";

        /// <summary>The size class.</summary>
        public SizeClassEnum SizeClass { get; set; } = SizeClassEnum.Small;

        /// <summary>The server's slice cap for the size class.</summary>
        public int RecommendedCap { get; set; } = 1;

        /// <summary>The cap the plan is held to, or null when unlimited.</summary>
        public int? SliceCap { get; set; } = null;

        /// <summary>Where <see cref="SliceCap"/> came from.</summary>
        public SliceCapSourceEnum CapSource { get; set; } = SliceCapSourceEnum.Probe;

        /// <summary>Existing tracked files the request names (paths, modules or defined symbols).</summary>
        public int NamedFiles { get; set; } = 0;

        /// <summary>Paths the request names that do not exist yet (files to create).</summary>
        public int NewFiles { get; set; } = 0;

        /// <summary>Lines in the named existing files.</summary>
        public int CoveredLines { get; set; } = 0;

        /// <summary>Tracked files in the repository.</summary>
        public int RepositoryFiles { get; set; } = 0;

        /// <summary>Median changed lines of recent completed Worker missions on the vessel, or null when there were none.</summary>
        public int? RecentDiffLines { get; set; } = null;

        /// <summary>Completed Worker missions the median was taken over.</summary>
        public int RecentDiffSamples { get; set; } = 0;

        /// <summary>The named files with their line counts and the new paths, at most 20, for example "tally/orders.py (103 lines)".</summary>
        [CollectionBound(20, Reason = "SizeProbe.MaxEvidence")]
        public List<string> Evidence { get; set; } = new List<string>();

        /// <summary>How long the probe took, in milliseconds.</summary>
        public long ProbeMs { get; set; } = 0;

        /// <summary>Over-cap plans already sent back (R17-5.4); one at most.</summary>
        public int CapBounces { get; set; } = 0;

        /// <summary>When the probe ran.</summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
