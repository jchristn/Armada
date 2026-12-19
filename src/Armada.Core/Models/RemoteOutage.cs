namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A remote that git could not reach, kept until a fetch succeeds so that a restart does not forget it.
    /// </summary>
    internal sealed class RemoteOutage
    {
        /// <summary>When the first fetch or push failed (UTC).</summary>
        public DateTime SinceUtc { get; set; }

        /// <summary>When the queue tries again (UTC).</summary>
        public DateTime NextTryUtc { get; set; }

        /// <summary>Failed tries so far.</summary>
        public int Tries { get; set; } = 0;

        /// <summary>Repository whose merges wait.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>What git said last, shortened.</summary>
        public string Error { get; set; } = "";
    }
}
