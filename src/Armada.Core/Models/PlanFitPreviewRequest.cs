namespace Armada.Core.Models
{
    /// <summary>
    /// Run the plan validator and the fit check on a draft plan, changing nothing (AG-6.3).
    /// </summary>
    public class PlanFitPreviewRequest
    {
        /// <summary>
        /// The plan, as an Architect submits it (contract v4 or v5).
        /// </summary>
        public ArchitectPlan? Plan { get; set; } = null;

        /// <summary>
        /// The vessel the plan is for (vsl_ prefix), whose worker envelope is a ceiling, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// The executive that would dispatch it (emp_ prefix or name), whose ChooseCaptain scope bounds the captain
        /// targets, or null. An executive's own call uses itself.
        /// </summary>
        public string? Executive { get; set; } = null;
    }
}
