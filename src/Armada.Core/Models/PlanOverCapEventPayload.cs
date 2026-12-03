namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Payload of the <c>voyage.plan_over_cap</c> event (R17-5.4): an Architect plan accepted above its slice cap.
    /// </summary>
    public sealed class PlanOverCapEventPayload
    {
        #region Public-Members

        /// <summary>Slices in the accepted plan.</summary>
        public int SliceCount { get; set; } = 0;

        /// <summary>The cap it exceeded.</summary>
        public int SliceCap { get; set; } = 0;

        /// <summary>Where the cap came from.</summary>
        public SliceCapSourceEnum CapSource { get; set; } = SliceCapSourceEnum.Probe;

        /// <summary>The size probe's class.</summary>
        public SizeClassEnum SizeClass { get; set; } = SizeClassEnum.Small;

        /// <summary>Over-cap plans sent back before this one was accepted (0 when the repair was not possible).</summary>
        public int Bounces { get; set; } = 0;

        #endregion
    }
}
