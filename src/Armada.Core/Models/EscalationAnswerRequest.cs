namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// An answer to an escalation.
    /// </summary>
    public class EscalationAnswerRequest
    {
        /// <summary>
        /// The option chosen, counted from 1, or null for an answer in words only.
        /// </summary>
        public int? Option { get; set; } = null;

        /// <summary>
        /// The answer in words. Required when no option is chosen.
        /// </summary>
        public string? Answer { get; set; } = null;
    }
}
