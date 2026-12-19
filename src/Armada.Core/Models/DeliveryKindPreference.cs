namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// How the items of one kind reach a person, apart from their tier.
    /// </summary>
    public class DeliveryKindPreference
    {
        /// <summary>
        /// Needs You kind, for example proposal or failed.
        /// </summary>
        public string Kind { get; set; } = String.Empty;

        /// <summary>
        /// Mode.
        /// </summary>
        public DeliveryModeEnum Mode { get; set; } = DeliveryModeEnum.PushNow;
    }
}
