namespace Armada.Core.Models
{
    /// <summary>
    /// What the wake scheduler did with a trigger's request.
    /// </summary>
    public class TriggerWakeResult
    {
        /// <summary>
        /// The wake (wak_ prefix), or null when none started.
        /// </summary>
        public string? WakeId { get; set; } = null;

        /// <summary>
        /// The management thread the digest was filed in (cnv_ prefix), for an employee without a standing order, or null.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// True when a freeze, a guard or the order's state stopped it; Reason says which.
        /// </summary>
        public bool Skipped { get; set; } = false;

        /// <summary>
        /// Why it was skipped, or null.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
