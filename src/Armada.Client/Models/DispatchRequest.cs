namespace Armada.Client.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// One mission to dispatch, on its own or inside a voyage create request. <see cref="Key"/>, <see cref="ParentKey"/>,
    /// <see cref="OwnedPaths"/>, <see cref="Estimate"/> and <see cref="Verifier"/> are for a voyage: the Admiral refuses them on
    /// a mission dispatched on its own.
    /// </summary>
    public class DispatchRequest
    {
        #region Public-Members

        /// <summary>
        /// Target vessel id, or null inside a voyage that sets the vessel.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Mission title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Mission description, or null.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Priority (lower runs first), or null for the server default.
        /// </summary>
        public int? Priority { get; set; } = null;

        /// <summary>
        /// True for evaluation work: the mission's stage outcomes never count as production data. A mission added to an
        /// evaluation voyage is flagged regardless. Default false.
        /// </summary>
        public bool IsEvaluation { get; set; } = false;

        /// <summary>
        /// Optional key naming this mission within a voyage create request, so a later mission can name it as ParentKey.
        /// </summary>
        public string? Key { get; set; } = null;

        /// <summary>
        /// Optional Key of an earlier mission in the same voyage create request; this mission becomes its child.
        /// </summary>
        public string? ParentKey { get; set; } = null;

        /// <summary>
        /// ID of a finished mission of the same vessel, in any voyage, whose work has not landed: this mission starts from its
        /// branch instead of the default branch, and landing it lands that work too. Only for a mission with no ParentKey.
        /// </summary>
        public string? StartFromMissionId { get; set; } = null;

        /// <summary>
        /// Files or directories (trailing slash) this mission may change.
        /// </summary>
        public List<string>? OwnedPaths { get; set; } = null;

        /// <summary>
        /// Optional branch relationship to the parent: New, ContinueParent or ForkFromParent.
        /// </summary>
        public Armada.Core.Enums.MissionBranchStrategyEnum? BranchStrategy { get; set; } = null;

        /// <summary>
        /// Optional employee (for example Worker, Judge, Test Engineer). When every mission of a voyage names one and no
        /// pipeline is given, each runs as a single stage with its employee; a multi-stage pipeline ignores it.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty the work has. Null is the first duty of the employee named. With no employee, the built-in employee of the duty does the work.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Optional mode: Implementation (default), or the read-only report modes Audit and Research.
        /// </summary>
        public Armada.Core.Enums.MissionModeEnum? Mode { get; set; } = null;

        /// <summary>
        /// Optional workspace kind: Dock (default, a worktree of the vessel), Scratch (a plain directory) or None (no files).
        /// A Scratch or None mission needs no vessel and lands nothing.
        /// </summary>
        public WorkspaceKindEnum? WorkspaceKind { get; set; } = null;

        /// <summary>
        /// What a Scratch workspace starts with and whether the employee keeps it, or null for an empty one.
        /// </summary>
        public Armada.Core.Models.ScratchWorkspaceRequest? Workspace { get; set; } = null;

        /// <summary>
        /// Optional preferred captain (cpt_ prefix). When set and free, dispatch assigns it; when busy, dispatch falls back
        /// by <see cref="Tier"/>.
        /// </summary>
        public string? RequestedCaptainId { get; set; } = null;

        /// <summary>
        /// Optional minimum or fallback capability tier.
        /// </summary>
        public Armada.Core.Enums.CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Optional captain target (1.6.0): a captain, any captain on a runtime login, or any captain of a runtime (with an
        /// optional model), with an optional strategy (MostRemainingAllowance is lowest usage) and whether to wait for a
        /// match. Wins over <see cref="RequestedCaptainId"/> when both are sent.
        /// </summary>
        public Armada.Core.Models.CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Optional size of the work. With an estimate or a verifier on any mission, the voyage passes the fit check before
        /// anything is created, and one that does not fit is refused with PlanDoesNotFit.
        /// </summary>
        public Armada.Core.Models.SliceEstimate? Estimate { get; set; } = null;

        /// <summary>
        /// Optional employee that does the verifying stages of this mission. It is never the employee that builds it.
        /// </summary>
        public string? Verifier { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public DispatchRequest()
        {
        }

        #endregion
    }
}
