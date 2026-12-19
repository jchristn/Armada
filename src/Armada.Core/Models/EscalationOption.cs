namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One choice an escalation offers.
    /// </summary>
    public class EscalationOption
    {
        /// <summary>
        /// What is chosen, in a few words.
        /// </summary>
        public string Label { get; set; } = String.Empty;

        /// <summary>
        /// What choosing it means, or null.
        /// </summary>
        public string? Detail { get; set; } = null;
    }
}
