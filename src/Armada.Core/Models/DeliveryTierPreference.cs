namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// How the items of one tier reach a person.
    /// </summary>
    public class DeliveryTierPreference
    {
        /// <summary>
        /// Tier: Decision (work waits for an answer), Problem (work stopped) or Notice.
        /// </summary>
        public InboxTierEnum Tier { get; set; } = InboxTierEnum.Decision;

        /// <summary>
        /// Mode.
        /// </summary>
        public DeliveryModeEnum Mode { get; set; } = DeliveryModeEnum.PushNow;

        /// <summary>
        /// Whether this is the default rather than the person's choice. Ignored on a write.
        /// </summary>
        public bool IsDefault { get; set; } = false;
    }
}
