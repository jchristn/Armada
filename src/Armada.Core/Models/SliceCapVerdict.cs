namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// An Architect plan measured against its slice cap (R17-5.4).
    /// </summary>
    public sealed class SliceCapVerdict
    {
        #region Public-Members

        /// <summary>What to do with the plan.</summary>
        public SliceCapDecisionEnum Decision { get; set; } = SliceCapDecisionEnum.Within;

        /// <summary>Slices in the plan.</summary>
        public int SliceCount { get; set; } = 0;

        /// <summary>The probe the cap came from, or null when none was recorded.</summary>
        public SizeProbeResult? Probe { get; set; } = null;

        /// <summary>Why the plan is over its cap, for the repair note and the event; null when within.</summary>
        public string? Reason { get; set; } = null;

        #endregion
    }
}
