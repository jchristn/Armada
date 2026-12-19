namespace Armada.Client.Models
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Request to create (dispatch) a voyage of missions.
    /// </summary>
    public class VoyageCreateRequest
    {
        #region Public-Members

        /// <summary>Per-run tool permission and mission review approval choices.</summary>
        public Armada.Core.Models.RunApprovalOptions? ApprovalOptions { get; set; } = null;

        /// <summary>
        /// Voyage title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Voyage description, or null.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Target vessel id, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Pipeline id, or null to inherit.
        /// </summary>
        public string? PipelineId { get; set; } = null;

        /// <summary>
        /// Pipeline name, or null.
        /// </summary>
        public string? Pipeline { get; set; } = null;

        /// <summary>
        /// Missions to dispatch. Never null.
        /// </summary>
        public List<DispatchRequest> Missions { get; set; } = new List<DispatchRequest>();

        /// <summary>
        /// Selected playbooks, or null.
        /// </summary>
        public List<Armada.Core.Models.SelectedPlaybook>? SelectedPlaybooks { get; set; } = null;

        /// <summary>
        /// Linked backlog item id, or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Captain assignments per pipeline step, or null.
        /// </summary>
        public List<Armada.Core.Models.CaptainAssignmentOverride>? CaptainAssignments { get; set; } = null;

        /// <summary>
        /// Optional default captain target (1.6.0) for every mission that names neither its own CaptainTarget nor a
        /// RequestedCaptainId, for example any Codex or lowest usage Claude Code. Null leaves missions as sent.
        /// </summary>
        public Armada.Core.Models.CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Optional landing mode for this voyage's missions; null inherits the vessel's, then the global default.
        /// </summary>
        public Armada.Core.Enums.LandingModeEnum? LandingMode { get; set; } = null;

        /// <summary>
        /// True for evaluation work: the voyage and every mission it creates are flagged IsEvaluation, so their stage
        /// outcomes never count as production data. Default false.
        /// </summary>
        public bool IsEvaluation { get; set; } = false;

        /// <summary>
        /// Create the voyage empty, to add its missions later with their VoyageId. Without it a voyage needs a vessel and
        /// at least one mission, and with it the voyage takes no missions. Default false.
        /// </summary>
        public bool Draft { get; set; } = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public VoyageCreateRequest()
        {
        }

        #endregion
    }
}
