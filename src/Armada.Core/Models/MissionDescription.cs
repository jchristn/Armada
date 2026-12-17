namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Describes a mission's title and description for voyage dispatch.
    /// Carries a mission title and description as a dedicated model.
    /// </summary>
    public class MissionDescription
    {
        #region Public-Members

        /// <summary>
        /// Mission title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Mission description.
        /// </summary>
        public string Description { get; set; } = "";

        /// <summary>
        /// Optional required capability tier for dispatch routing (Economy/Standard/Premium). Null routes
        /// to any idle captain. When a preferred captain is set via <see cref="RequestedCaptainId"/>, this is
        /// the fallback tier used when that captain is busy.
        /// </summary>
        public Armada.Core.Enums.CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Optional preferred (dictated) captain identifier for this mission, referenced by captain id
        /// (cpt_ prefix). When set and idle, dispatch assigns it; when busy, dispatch falls back by
        /// <see cref="Tier"/>. Null means normal employee/tier routing.
        /// </summary>
        public string? RequestedCaptainId { get; set; } = null;

        /// <summary>
        /// Optional captain target for this mission's first stage: a specific captain, any captain on a runtime login,
        /// or any captain of a runtime, with an optional strategy and strictness. When both this and
        /// <see cref="RequestedCaptainId"/> are set, the target wins. Null routes as before.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Optional employee for this mission (REST, MCP, fleet actions). When every mission of a dispatch carries a
        /// employee and no pipeline is named, the vessel and fleet default pipelines are skipped and each mission runs as
        /// a single stage with its employee; with a single-stage pipeline the employee replaces the stage employee (the
        /// stage's review policy still applies); a multi-stage pipeline decides its own employees and this is ignored.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty the work has. Null is the first duty of the employee named. With no employee, the built-in employee of the duty does the work.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Mission mode: Implementation (default), or the read-only report modes Audit and Research. Every mission
        /// created from this description, including each pipeline stage, gets this mode.
        /// </summary>
        public Armada.Core.Enums.MissionModeEnum Mode { get; set; } = Armada.Core.Enums.MissionModeEnum.Implementation;

        /// <summary>
        /// Request-local key for this mission, so another description in the same dispatch can name it as its parent.
        /// </summary>
        public string? Key { get; set; } = null;

        /// <summary>
        /// Key of an earlier description in the same dispatch whose mission is this one's hierarchy parent (D13). The
        /// child starts when the parent's terminal pipeline stage finishes; an unknown or later key is rejected.
        /// </summary>
        public string? ParentKey { get; set; } = null;

        /// <summary>
        /// Branch strategy for a child: <c>ContinueParent</c> or <c>ForkFromParent</c>. Null applies the default rule (the
        /// first child continues the parent's branch and later children fork from its head).
        /// </summary>
        public Armada.Core.Enums.MissionBranchStrategyEnum? BranchStrategy { get; set; } = null;

        /// <summary>
        /// Files or directories this mission may change (a trailing <c>/</c> is a directory prefix). Stored on every
        /// stage and named in the captain's instructions; missions that can run at the same time should not overlap.
        /// </summary>
        [Armada.Core.Services.CollectionBound(Armada.Core.Services.CollectionLimits.MaxConfigItems)]
        public List<string>? OwnedPaths { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public MissionDescription()
        {
        }

        /// <summary>
        /// Instantiate with title and description.
        /// </summary>
        /// <param name="title">Mission title.</param>
        /// <param name="description">Mission description.</param>
        public MissionDescription(string title, string description)
        {
            Title = title ?? "";
            Description = description ?? "";
        }

        #endregion
    }
}
