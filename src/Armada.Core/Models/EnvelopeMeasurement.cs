namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// The envelope the Admiral measured from an employee's own track record (AG-6.1): the largest size band the
    /// employee passed first time in at least eight of its last ten attempts at that band, for one duty and tier. It is
    /// advice until someone accepts it.
    /// </summary>
    public class EnvelopeMeasurement
    {
        /// <summary>
        /// The duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// The tier, or null when the attempts ran on captains of no known tier.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// The largest size band that qualifies, or null when none does yet.
        /// </summary>
        public SizeBandEnum? SizeBand { get; set; } = null;

        /// <summary>
        /// Most files of the band, or null for no limit (Large).
        /// </summary>
        public int? MaxFiles { get; set; } = null;

        /// <summary>
        /// Most steps of the band, or null for no limit (Large).
        /// </summary>
        public int? MaxSteps { get; set; } = null;

        /// <summary>
        /// Most context of the band in tokens, or null for no limit (Large).
        /// </summary>
        public int? MaxContextTokens { get; set; } = null;

        /// <summary>
        /// Attempts at the chosen band that were counted (at most ten), or at the smallest band when none qualifies.
        /// </summary>
        public int SampleCount { get; set; } = 0;

        /// <summary>
        /// Of those, the ones that passed first time.
        /// </summary>
        public int FirstPassCount { get; set; } = 0;

        /// <summary>
        /// Every attempt with an estimate that was read for this duty and tier.
        /// </summary>
        public int AttemptsRead { get; set; } = 0;

        /// <summary>
        /// Whether a configured envelope of the same duty and tier has these limits already.
        /// </summary>
        public bool Accepted { get; set; } = false;

        /// <summary>
        /// In plain words, what was measured.
        /// </summary>
        public string Summary { get; set; } = "";
    }
}
