namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// How long one completed mission (one pipeline stage) ran on its captain: from its start to its completion.
    /// Read in bulk for a captain's recent history (newest first) to estimate stage durations.
    /// </summary>
    public sealed class MissionDurationSample
    {
        /// <summary>
        /// Mission identifier.
        /// </summary>
        public string MissionId { get; set; } = String.Empty;

        /// <summary>
        /// Employee the mission ran as, or null for a mission without one.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// When the mission started (UTC).
        /// </summary>
        public DateTime StartedUtc { get; set; }

        /// <summary>
        /// When the mission completed (UTC).
        /// </summary>
        public DateTime CompletedUtc { get; set; }

        /// <summary>
        /// Wall-clock duration, never negative.
        /// </summary>
        public TimeSpan Duration
        {
            get { return CompletedUtc > StartedUtc ? CompletedUtc - StartedUtc : TimeSpan.Zero; }
        }
    }
}
