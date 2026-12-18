namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// How one item reaches one person now.
    /// </summary>
    public class DeliveryDecision
    {
        /// <summary>
        /// The mode that applies.
        /// </summary>
        public DeliveryModeEnum Mode { get; set; } = DeliveryModeEnum.PushNow;

        /// <summary>
        /// Whether a push is sent now.
        /// </summary>
        public bool Push { get; set; } = true;

        /// <summary>
        /// Why: kind, tier, default or quiet_hours.
        /// </summary>
        public string Reason { get; set; } = String.Empty;
    }
}
