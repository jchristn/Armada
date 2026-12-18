namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The containment level in use and what it protects (AG-2.10). Each text comes with its catalog key, so a client shows it
    /// in the person's language.
    /// </summary>
    public class ContainmentStatement
    {
        /// <summary>
        /// The level.
        /// </summary>
        public ContainmentLevelEnum Level { get; set; } = ContainmentLevelEnum.Unknown;

        /// <summary>
        /// What the level protects, in English.
        /// </summary>
        public string Protects { get; set; } = "";

        /// <summary>
        /// Catalog key of <see cref="Protects"/>.
        /// </summary>
        public string ProtectsKey { get; set; } = "";

        /// <summary>
        /// The fact that decided the level, in English.
        /// </summary>
        public string Reason { get; set; } = "";

        /// <summary>
        /// Catalog key of <see cref="Reason"/>.
        /// </summary>
        public string ReasonKey { get; set; } = "";

        /// <summary>
        /// Values of the placeholders of <see cref="ReasonKey"/>, or null when it has none.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The values of one sentence")]
        public Dictionary<string, string>? ReasonParams { get; set; } = null;

        /// <summary>
        /// Advice for a grant that should wait for the Separate account level, in English, or null.
        /// </summary>
        public string? Recommendation { get; set; } = null;

        /// <summary>
        /// Catalog key of <see cref="Recommendation"/>, or null.
        /// </summary>
        public string? RecommendationKey { get; set; } = null;
    }
}
