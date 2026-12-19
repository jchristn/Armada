namespace Armada.Server
{
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Runtime.InteropServices;
    using System.Text.Json;
    using SyslogLogging;
    using Voltaic;
    using Armada.Core;
    using ArmadaConstants = Armada.Core.Constants;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server.Mcp;
    using Armada.Server.WebSocket;

    /// <summary>
    /// Request model for creating a voyage via API.
    /// </summary>
    public class VoyageRequest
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
        public string Description { get; set; } = "";

        /// <summary>
        /// Target vessel identifier.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Pipeline ID to use for this voyage (overrides vessel/fleet default).
        /// </summary>
        public string? PipelineId { get; set; }

        /// <summary>
        /// Pipeline name to use (convenience alias for PipelineId -- resolves by name).
        /// </summary>
        public string? Pipeline { get; set; }

        /// <summary>
        /// List of missions to create.
        /// </summary>
        public List<MissionRequest> Missions { get; set; } = new List<MissionRequest>();

        /// <summary>
        /// Ordered playbooks to apply to every mission in the voyage.
        /// </summary>
        public List<SelectedPlaybook> SelectedPlaybooks { get; set; } = new List<SelectedPlaybook>();

        /// <summary>
        /// Optional objective identifier to link when the voyage is created from scoped intake work.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Optional per-employee captain overrides for this voyage. Each entry binds a pipeline step
        /// (employee) to a preferred captain and a fallback tier, applied to every mission of that employee in
        /// the voyage (including fan-out missions). Persisted to the voyage and resolved at assignment time.
        /// </summary>
        public List<CaptainAssignmentOverride>? CaptainAssignments { get; set; } = null;

        /// <summary>
        /// Optional default captain target (1.6.0) for every mission that names neither CaptainTarget nor
        /// RequestedCaptainId, for example any Codex or lowest usage Claude Code. Null leaves missions as sent.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Optional landing mode for this voyage's missions (LocalMerge, MergeAndPush, PullRequest, MergeQueue, None).
        /// Null inherits the vessel's landing mode, then the global default.
        /// </summary>
        public LandingModeEnum? LandingMode { get; set; } = null;

        /// <summary>
        /// True for evaluation work (fixture battery, model evaluation). The voyage and every mission it creates are
        /// flagged IsEvaluation, so their stage outcomes never count as production data. Default false.
        /// </summary>
        public bool IsEvaluation { get; set; } = false;

        /// <summary>
        /// Create the voyage empty, to add its missions later with their VoyageId. Without it a voyage needs a vessel and
        /// at least one mission, and with it the voyage takes no missions. Default false.
        /// </summary>
        public bool Draft { get; set; } = false;
    }
}
