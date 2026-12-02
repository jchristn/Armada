namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// One cached <see cref="CaptainFreeSlotEstimator"/> result: the running missions it was computed for, when, and the
    /// estimate.
    /// </summary>
    public sealed class CaptainFreeSlotEstimate
    {
        /// <summary>
        /// Sorted, comma-separated identifiers of the missions the captain was running.
        /// </summary>
        public string Signature { get; set; } = String.Empty;

        /// <summary>
        /// When the estimate was computed (UTC).
        /// </summary>
        public DateTime ComputedUtc { get; set; }

        /// <summary>
        /// The estimated free time, or null when none could be computed.
        /// </summary>
        public DateTime? FreeUtc { get; set; }
    }
}
