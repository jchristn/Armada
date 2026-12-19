namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A wake asked for now rather than by the schedule: a person or the order's owner waking an order by hand, or a trigger
    /// firing (AG-5.7), which asks only through <see cref="Armada.Core.Services.Interfaces.IWakeScheduler"/>.
    /// </summary>
    public class WakeRequest
    {
        /// <summary>
        /// The standing order to wake.
        /// </summary>
        public string StandingOrderId { get; set; } = String.Empty;

        /// <summary>
        /// What fired it. Schedule is not accepted here.
        /// </summary>
        public WakeSourceEnum Source { get; set; } = WakeSourceEnum.Manual;

        /// <summary>
        /// What fired it, by id: the trigger, or the person.
        /// </summary>
        public string? SourceReference { get; set; } = null;

        /// <summary>
        /// Text that comes with it, for the wake turn to read: a person's note, or a trigger's digest. It is delivered as
        /// untrusted content when a trigger sends it.
        /// </summary>
        public string? Note { get; set; } = null;

        /// <summary>
        /// The lineage that caused it, when an Armada event fired a trigger. The wake's lineage records it as its cause.
        /// </summary>
        public LineagePosition? Cause { get; set; } = null;

        /// <summary>
        /// Whether something changed that brings the order back to its minimum interval, as a trigger does. A manual wake
        /// moves nothing.
        /// </summary>
        public bool BackToMinimum { get; set; } = false;
    }
}
