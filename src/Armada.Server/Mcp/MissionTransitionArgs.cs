namespace Armada.Server.Mcp
{
    /// <summary>
    /// MCP tool arguments for transitioning a mission to a new status.
    /// </summary>
    public class MissionTransitionArgs
    {
        /// <summary>
        /// Mission ID (msn_ prefix).
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// Target status: Pending, Assigned, InProgress, WorkProduced, Testing, Review, Complete, Failed, LandingFailed, Cancelled.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>Published integration branch for Complete with landing mode None; defaults to the vessel default branch.</summary>
        public string? TargetBranch { get; set; } = null;
    }
}
