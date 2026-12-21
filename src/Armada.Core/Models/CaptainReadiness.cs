namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Whether one captain that a person may choose for a conversation can answer now.
    /// </summary>
    public class CaptainReadiness
    {
        /// <summary>
        /// Captain id (cpt_ prefix).
        /// </summary>
        public string CaptainId { get; set; } = String.Empty;

        /// <summary>
        /// Captain name.
        /// </summary>
        public string CaptainName { get; set; } = String.Empty;

        /// <summary>
        /// Ready, Busy, Paused or SignedOut.
        /// </summary>
        public TurnReadinessEnum State { get; set; } = TurnReadinessEnum.Ready;

        /// <summary>
        /// UTC time a pause ends, or null when it is not known.
        /// </summary>
        public DateTime? UntilUtc { get; set; } = null;
    }
}
