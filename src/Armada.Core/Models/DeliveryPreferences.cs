namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// How Needs You items reach one person (AG-5.12): a mode per tier, a mode per kind that wins over its tier, and quiet hours
    /// in the person's own time zone. The category switches of each phone stay as a second filter for that phone.
    /// </summary>
    public class DeliveryPreferences
    {
        /// <summary>
        /// The person (usr_).
        /// </summary>
        public string UserId { get; set; } = String.Empty;

        /// <summary>
        /// The mode of each tier: what the person chose, or the default.
        /// </summary>
        [CollectionBound(16, Reason = "One per inbox tier")]
        public List<DeliveryTierPreference> Tiers { get; set; } = new List<DeliveryTierPreference>();

        /// <summary>
        /// Kinds the person set apart from their tier.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "At most one per inbox kind")]
        public List<DeliveryKindPreference> Kinds { get; set; } = new List<DeliveryKindPreference>();

        /// <summary>
        /// Quiet hours, or null for none.
        /// </summary>
        public QuietHours? QuietHours { get; set; } = null;
    }
}
