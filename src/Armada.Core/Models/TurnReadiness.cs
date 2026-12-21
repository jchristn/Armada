namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Whether an employee can answer the caller now, and who can change it when it cannot.
    /// </summary>
    public class TurnReadiness
    {
        /// <summary>
        /// Whether a captain can answer.
        /// </summary>
        public TurnReadinessEnum State { get; set; } = TurnReadinessEnum.Ready;

        /// <summary>
        /// The captain the state is about: the one that can answer soonest. Null when there is none.
        /// </summary>
        public string? CaptainName { get; set; } = null;

        /// <summary>
        /// UTC time a pause ends, or null when it is not known.
        /// </summary>
        public DateTime? UntilUtc { get; set; } = null;

        /// <summary>
        /// The caller can add a captain or sign one in.
        /// </summary>
        public bool CanChange { get; set; } = false;

        /// <summary>
        /// Names of administrators who can, at most three. Empty when a captain can answer or the caller can change it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "At most three names")]
        public List<string> People { get; set; } = new List<string>();

        /// <summary>
        /// The captains the caller may choose for a conversation, the soonest answer first. Null unless it was asked for.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The captains that answer soonest")]
        public List<CaptainReadiness>? Captains { get; set; } = null;
    }
}
