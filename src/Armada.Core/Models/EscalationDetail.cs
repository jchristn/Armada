namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// An escalation with its history.
    /// </summary>
    public class EscalationDetail
    {
        /// <summary>
        /// The escalation.
        /// </summary>
        public Escalation Escalation { get; set; } = new Escalation();

        /// <summary>
        /// Its history, oldest first, at most 100 steps.
        /// </summary>
        [CollectionBound(100, Reason = "ManagerEscalationService.MaxSteps")]
        public List<EscalationStep> Steps { get; set; } = new List<EscalationStep>();
    }
}
