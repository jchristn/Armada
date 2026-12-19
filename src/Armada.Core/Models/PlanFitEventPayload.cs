namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Payload of the plan.fit event: a plan of a Plan stage was checked before dispatch (AG-6.3).
    /// </summary>
    public class PlanFitEventPayload
    {
        /// <summary>
        /// The plan (its Plan stage mission, msn_ prefix).
        /// </summary>
        public string PlanId { get; set; } = "";

        /// <summary>
        /// Whether it may be dispatched.
        /// </summary>
        public bool Fits { get; set; } = true;

        /// <summary>
        /// The worst slice result.
        /// </summary>
        public SliceFitResultEnum Result { get; set; } = SliceFitResultEnum.Fits;

        /// <summary>
        /// Slices in the plan.
        /// </summary>
        public int Slices { get; set; } = 0;

        /// <summary>
        /// Findings of the validator and the fit check.
        /// </summary>
        public int Findings { get; set; } = 0;

        /// <summary>
        /// What happens next: Dispatched, SentBack (to the planner with the findings) or Escalated.
        /// </summary>
        public string Outcome { get; set; } = "Dispatched";
    }
}
