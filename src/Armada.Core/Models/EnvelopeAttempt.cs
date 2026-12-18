namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One first attempt of an employee at a slice, as the measured envelope reads it (AG-6.1): its size band, whether
    /// it passed first time, and the duty and tier it ran at.
    /// </summary>
    public class EnvelopeAttempt
    {
        /// <summary>
        /// The mission (msn_ prefix).
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// The duty of the stage.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// The tier of the captain it ran on, or null.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// The size band of its estimate.
        /// </summary>
        public SizeBandEnum SizeBand { get; set; } = SizeBandEnum.Small;

        /// <summary>
        /// Whether it passed on the first attempt, with no rework and no tier-up.
        /// </summary>
        public bool FirstPass { get; set; } = false;

        /// <summary>
        /// When it ended.
        /// </summary>
        public DateTime EndedUtc { get; set; } = DateTime.UtcNow;
    }
}
