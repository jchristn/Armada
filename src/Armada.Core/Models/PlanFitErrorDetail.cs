namespace Armada.Core.Models
{
    /// <summary>
    /// Data of a refusal with code PlanDoesNotFit: the fit report of the dispatch.
    /// </summary>
    public class PlanFitErrorDetail
    {
        /// <summary>
        /// Always PlanDoesNotFit.
        /// </summary>
        public string Code { get; set; } = PlanDoesNotFitException.ErrorCode;

        /// <summary>
        /// Every slice and finding.
        /// </summary>
        public PlanFitReport? Report { get; set; } = null;
    }
}
