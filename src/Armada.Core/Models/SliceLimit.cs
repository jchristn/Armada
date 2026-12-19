namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The effective limit of a slice (AG-6.1): the smallest of the employee's envelope, the vessel's worker envelope
    /// and the mission's own, with the captain's served context beside it.
    /// </summary>
    public class SliceLimit
    {
        /// <summary>
        /// Most files, or null for no limit.
        /// </summary>
        public int? MaxFiles { get; set; } = null;

        /// <summary>
        /// Most steps, or null for no limit.
        /// </summary>
        public int? MaxSteps { get; set; } = null;

        /// <summary>
        /// Most context in tokens, or null for no limit.
        /// </summary>
        public int? MaxContextTokens { get; set; } = null;

        /// <summary>
        /// Capabilities a captain must record.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "A subset of WorkerEnvelopeRules.KnownTools")]
        public List<string> Capabilities { get; set; } = new List<string>();

        /// <summary>
        /// Where each limit came from, for example "maxFiles: employee envelope (Build, Economy)".
        /// </summary>
        [CollectionBound(16, Reason = "One per limited measure")]
        public List<string> Sources { get; set; } = new List<string>();
    }
}
