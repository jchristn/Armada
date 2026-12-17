namespace Armada.Server.Mcp
{
    using Armada.Core.Enums;

    /// <summary>
    /// MCP tool arguments for updating an existing mission.
    /// </summary>
    public class MissionUpdateArgs
    {
        /// <summary>
        /// Mission ID (msn_ prefix).
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// New mission title.
        /// </summary>
        public string? Title { get; set; }

        /// <summary>
        /// New mission description/instructions.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// New target vessel ID (vsl_ prefix).
        /// </summary>
        public string? VesselId { get; set; }

        /// <summary>
        /// New voyage association (vyg_ prefix).
        /// </summary>
        public string? VoyageId { get; set; }

        /// <summary>
        /// New priority (lower is higher priority).
        /// </summary>
        public int? Priority { get; set; }

        /// <summary>
        /// Git branch name for this mission.
        /// </summary>
        public string? BranchName { get; set; }

        /// <summary>
        /// Pull request URL.
        /// </summary>
        public string? PrUrl { get; set; }

        /// <summary>
        /// Parent mission ID for sub-tasks (msn_ prefix).
        /// </summary>
        public string? ParentMissionId { get; set; }

        /// <summary>
        /// Employee for this mission (e.g. Worker, Architect, Judge, Test Engineer).
        /// </summary>
        public string? Employee { get; set; }

        /// <summary>
        /// Duty the work has. Null is the first duty of the employee named. With no employee, the built-in employee of the duty does the work.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Execution mode: Implementation, Audit, or Research. Read-only modes (Audit, Research) produce a
        /// written report instead of a commit.
        /// </summary>
        public string? Mode { get; set; }

        /// <summary>
        /// Worker eligibility envelope to replace the mission's; {} clears it, null keeps the stored value.
        /// </summary>
        public Armada.Core.Models.WorkerEnvelope? WorkerEnvelope { get; set; }
    }
}
