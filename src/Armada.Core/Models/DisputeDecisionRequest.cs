namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A decision of a dispute.
    /// </summary>
    public class DisputeDecisionRequest
    {
        /// <summary>
        /// Uphold, Overrule, AmendPlan, AmendSpecification or Escalate. Required.
        /// </summary>
        public DisputeDecisionEnum? Decision { get; set; } = null;

        /// <summary>
        /// Why. Both employees read it. Required.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
