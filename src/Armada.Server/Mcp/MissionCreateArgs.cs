namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// MCP tool arguments for creating a standalone mission.
    /// </summary>
    public class MissionCreateArgs
    {
        /// <summary>
        /// Mission title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Mission description/instructions.
        /// </summary>
        public string Description { get; set; } = "";

        /// <summary>
        /// Target vessel ID (vsl_ prefix).
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Optional voyage ID to associate with (vyg_ prefix).
        /// </summary>
        public string? VoyageId { get; set; }

        /// <summary>
        /// Employee for this mission (e.g. Worker, Architect, Judge, Test Engineer).
        /// </summary>
        public string? Employee { get; set; }

        /// <summary>
        /// Duty the work has. Null is the first duty of the employee named. With no employee, the built-in employee of the duty does the work.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Execution mode: Implementation (default write mission), Audit, or Research (read-only modes that
        /// produce a written report instead of a commit). Null defaults to Implementation.
        /// </summary>
        public string? Mode { get; set; }

        /// <summary>
        /// Optional required capability tier for dispatch routing: Economy, Standard, or Premium.
        /// Null routes to any idle captain (default behavior).
        /// </summary>
        public string? Tier { get; set; }

        /// <summary>
        /// Ordered playbooks to apply during mission dispatch.
        /// </summary>
        public List<SelectedPlaybook> SelectedPlaybooks { get; set; } = new List<SelectedPlaybook>();

        /// <summary>
        /// True for evaluation work: the mission's stage outcomes never count as production data. A mission added to an
        /// evaluation voyage is flagged regardless. Default false.
        /// </summary>
        public bool IsEvaluation { get; set; } = false;

        /// <summary>
        /// Optional Worker eligibility envelope; it may only tighten the vessel default.
        /// </summary>
        public Armada.Core.Models.WorkerEnvelope? WorkerEnvelope { get; set; }

        /// <summary>
        /// Optional parent logical mission (msn_ prefix): the new mission starts once the parent's last stage finishes.
        /// </summary>
        public string? ParentMissionId { get; set; }

        /// <summary>
        /// Optional branch relationship to the parent: New (default), ContinueParent or ForkFromParent.
        /// </summary>
        public string? BranchStrategy { get; set; }

        /// <summary>
        /// Optional preferred captain (cpt_ prefix).
        /// </summary>
        public string? RequestedCaptainId { get; set; }

        /// <summary>
        /// Optional captain target; wins over <see cref="RequestedCaptainId"/>.
        /// </summary>
        public Armada.Core.Models.CaptainTarget? CaptainTarget { get; set; }

        /// <summary>
        /// Where the work runs: Dock (default), Scratch or None.
        /// </summary>
        public Armada.Core.Enums.WorkspaceKindEnum WorkspaceKind { get; set; } = Armada.Core.Enums.WorkspaceKindEnum.Dock;

        /// <summary>
        /// What a Scratch workspace starts with, or null for an empty directory.
        /// </summary>
        public Armada.Core.Models.ScratchWorkspaceRequest? Workspace { get; set; }
    }
}
