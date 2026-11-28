namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Usage read model for one runtime login (ML-4.5): the latest usage snapshot of each account the login's bound
    /// captains report, newest first. A login with no bound captains, or whose captains have not been captured yet,
    /// returns an empty list. Not thread safe.
    /// </summary>
    public class RuntimeLoginUsage
    {
        /// <summary>
        /// Maximum bound captains whose usage is read for one login. Default 100.
        /// </summary>
        public const int MaxCaptains = 100;

        /// <summary>
        /// Login identifier (rlg_ prefix).
        /// </summary>
        public string LoginId { get; set; } = "";

        /// <summary>
        /// Captains bound to the login whose usage was read, at most <see cref="MaxCaptains"/>.
        /// </summary>
        [CollectionBound(MaxCaptains)]
        public List<string> CaptainIds { get; set; } = new List<string>();

        /// <summary>
        /// Latest snapshots, one per account and host, newest first, at most <see cref="MaxCaptains"/>.
        /// </summary>
        [CollectionBound(MaxCaptains)]
        public List<UsageSnapshotView> Snapshots { get; set; } = new List<UsageSnapshotView>();

        /// <summary>
        /// When the read model was built (UTC).
        /// </summary>
        public DateTime EvaluatedUtc { get; set; } = DateTime.UtcNow;
    }
}
