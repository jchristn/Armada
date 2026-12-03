namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Observed stage durations of one captain, per persona (R17-5.17, R17-5.20).
    /// </summary>
    public sealed class CaptainStageSpeed
    {
        /// <summary>Captain identifier.</summary>
        public string CaptainId { get; set; } = "";

        /// <summary>Most completed stages considered per persona (the rolling window).</summary>
        public int Window { get; set; } = 50;

        /// <summary>Observation per persona the captain has completed stages for, by persona name.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One entry per persona, a configured catalog")]
        public List<StageDurationObservation> Personas { get; set; } = new List<StageDurationObservation>();

        /// <summary>Whether the captain is slow for at least one persona.</summary>
        public bool Slow { get; set; } = false;

        /// <summary>When this was computed.</summary>
        public DateTime ComputedUtc { get; set; } = DateTime.UtcNow;
    }
}
