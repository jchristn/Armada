namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to stopping a captain.
    /// </summary>
    public class CaptainStopResult
    {
        /// <summary>
        /// Always stopped.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// The planning session that was stopped to free the captain, or null.
        /// </summary>
        public string? PlanningSessionId { get; set; } = null;

        /// <summary>
        /// The objective refinement session that was stopped to free the captain, or null.
        /// </summary>
        public string? ObjectiveRefinementSessionId { get; set; } = null;
    }
}
