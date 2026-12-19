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
    /// Request model for a mission within a voyage request.
    /// </summary>
    public class MissionRequest
    {
        /// <summary>
        /// Mission title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Mission description.
        /// </summary>
        public string Description { get; set; } = "";

        /// <summary>
        /// Optional required/fallback capability tier for dispatch routing. When a preferred captain is set
        /// via <see cref="RequestedCaptainId"/>, this is the fallback tier used when that captain is busy.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Optional preferred (dictated) captain identifier for this mission. When set and idle, dispatch
        /// assigns it; when busy, dispatch falls back by <see cref="Tier"/>.
        /// </summary>
        public string? RequestedCaptainId { get; set; } = null;

        /// <summary>
        /// Optional captain target (1.6.0): a specific captain, any captain on a runtime login, or any captain of a
        /// runtime, with an optional selection strategy and whether to wait for a match. Equivalent to
        /// <see cref="RequestedCaptainId"/> for a Captain target; when both are sent the target wins.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Optional employee (for example Worker, Judge, Test Engineer). When every mission names one and no pipeline is
        /// given, each runs as a single stage with its employee; a single-stage pipeline takes this employee; a multi-stage
        /// pipeline decides its own employees and this is ignored.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty the work has. Null is the first duty of the employee named. With no employee, the built-in employee of the duty does the work.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Optional mode: Implementation (default), or the read-only report modes Audit and Research, whose empty diff
        /// counts as success. Applies to every stage of the mission.
        /// </summary>
        public MissionModeEnum? Mode { get; set; } = null;

        /// <summary>
        /// Where the work runs (2.0.0): Dock (default), Scratch or None. Every stage of the mission gets it, and only a dock
        /// lands.
        /// </summary>
        public WorkspaceKindEnum WorkspaceKind { get; set; } = WorkspaceKindEnum.Dock;

        /// <summary>
        /// What a Scratch workspace starts with, or null for an empty directory.
        /// </summary>
        public ScratchWorkspaceRequest? Workspace { get; set; } = null;

        /// <summary>
        /// Optional key naming this mission within the request, so a later mission can name it as its ParentKey.
        /// </summary>
        public string? Key { get; set; } = null;

        /// <summary>
        /// Optional Key of an earlier mission in the same request: this mission becomes its child and starts once the
        /// parent's last stage finishes. An unknown or later key is a 400 and creates nothing.
        /// </summary>
        public string? ParentKey { get; set; } = null;

        /// <summary>
        /// ID of a finished mission of the same vessel, in any voyage, whose work has not landed: this mission starts from its
        /// branch instead of the default branch, and landing it lands that work too. Only for a mission with no ParentKey.
        /// </summary>
        public string? StartFromMissionId { get; set; } = null;

        /// <summary>
        /// Optional branch relationship to the parent: New, ContinueParent or ForkFromParent. Defaults to New for a root
        /// and to ContinueParent for the first child of a parent.
        /// </summary>
        public MissionBranchStrategyEnum? BranchStrategy { get; set; } = null;

        /// <summary>
        /// Optional files or directories this mission may change; missions that can run at the same time should not
        /// overlap.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? OwnedPaths { get; set; } = null;

        /// <summary>
        /// Optional size of the work. When any mission of the voyage has an estimate or a verifier, the voyage passes the
        /// plan validator and the fit check first (PlanDoesNotFit).
        /// </summary>
        public SliceEstimate? Estimate { get; set; } = null;

        /// <summary>
        /// Optional employee (ID or name) that does the verifying stages of this mission; never its builder.
        /// </summary>
        public string? Verifier { get; set; } = null;
    }
}
