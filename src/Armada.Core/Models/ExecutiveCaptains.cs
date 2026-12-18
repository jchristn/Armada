namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Whether an executive has a captain that can run it. Its turns run only where Armada can hold an act for approval.
    /// </summary>
    public class ExecutiveCaptains
    {
        /// <summary>
        /// Active captains it may use.
        /// </summary>
        public int Allowed { get; set; } = 0;

        /// <summary>
        /// Of those, the ones whose runtime supports approval gating. With 0, the executive cannot answer.
        /// </summary>
        public int SupportApproval { get; set; } = 0;

        /// <summary>
        /// Runtimes that support approval gating.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One per runtime")]
        public List<AgentRuntimeEnum> SupportedRuntimes { get; set; } = new List<AgentRuntimeEnum>();
    }
}
