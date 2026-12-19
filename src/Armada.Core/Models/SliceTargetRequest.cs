namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Change a slice's employee or captain before the plan is dispatched (AG-6.2). A field left null keeps the plan's.
    /// </summary>
    public class SliceTargetRequest
    {
        /// <summary>
        /// The employee (emp_ prefix or name).
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// The captain target.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// The tier.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Why, recorded with the choice.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
