namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// MCP tool arguments for dispatching a voyage with missions.
    /// </summary>
    public class VoyageDispatchArgs
    {
        /// <summary>Per-run tool permission and mission review approval choices.</summary>
        public Armada.Core.Models.RunApprovalOptions? ApprovalOptions { get; set; } = null;

        /// <summary>
        /// Voyage title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Voyage description.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Target vessel ID.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// List of missions to create.
        /// </summary>
        public List<MissionDescription> Missions { get; set; } = new List<MissionDescription>();

        /// <summary>
        /// Pipeline ID to use for this dispatch (overrides vessel/fleet default).
        /// </summary>
        public string? PipelineId { get; set; }

        /// <summary>
        /// Pipeline name to use (convenience alias for pipelineId -- resolves by name).
        /// </summary>
        public string? Pipeline { get; set; }

        /// <summary>
        /// Ordered playbooks to apply during dispatch.
        /// </summary>
        public List<SelectedPlaybook> SelectedPlaybooks { get; set; } = new List<SelectedPlaybook>();

        /// <summary>
        /// Optional objective (obj_ prefix) to link the dispatched voyage to, matching the REST dispatch
        /// path. When set, the objective must exist or the dispatch is rejected.
        /// </summary>
        public string? ObjectiveId { get; set; }

        /// <summary>
        /// Optional per-employee captain overrides for this voyage. Each entry binds a pipeline step (employee)
        /// to a preferred captain and a fallback tier, applied to every mission of that employee.
        /// </summary>
        public List<CaptainAssignmentOverride>? CaptainAssignments { get; set; } = null;

        /// <summary>
        /// Optional default captain target for every mission that names neither a target nor a requested captain.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Landing mode for this voyage, overriding the vessel and server default; null keeps them.
        /// </summary>
        public Armada.Core.Enums.LandingModeEnum? LandingMode { get; set; } = null;

        /// <summary>
        /// True for evaluation work: the voyage and every mission it creates are flagged IsEvaluation. Default false.
        /// </summary>
        public bool IsEvaluation { get; set; } = false;

        /// <summary>
        /// Create the voyage empty, to add its missions later with their VoyageId. Without it a voyage needs a vessel and
        /// at least one mission, and with it the voyage takes no missions. Default false.
        /// </summary>
        public bool Draft { get; set; } = false;
    }
}
