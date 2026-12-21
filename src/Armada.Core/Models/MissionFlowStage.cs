namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One stage of a <see cref="MissionFlow"/>: one mission row, with every run it took. What was not recorded is null, never zero.
    /// </summary>
    public class MissionFlowStage
    {
        #region Public-Members

        /// <summary>Mission of the stage (msn_ prefix).</summary>
        public string MissionId { get; set; } = "";

        /// <summary>Title of the mission.</summary>
        public string Title { get; set; } = "";

        /// <summary>Status now.</summary>
        public MissionStatusEnum Status { get; set; } = MissionStatusEnum.Pending;

        /// <summary>Employee, or null.</summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>Name of the employee, or null when the mission names none.</summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>What the stage does, or null when the mission names neither a duty nor a known employee.</summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>Stage this one follows, or null for the first.</summary>
        public string? DependsOnMissionId { get; set; } = null;

        /// <summary>Mission this one rescues, or null.</summary>
        public string? RescueOfMissionId { get; set; } = null;

        /// <summary>Rework round of work that was sent back, 0 for all other stages (the reviewers of a rework too).</summary>
        public int ReworkRound { get; set; } = 0;

        /// <summary>Whether the rework went to a stronger captain.</summary>
        public bool ReworkTieredUp { get; set; } = false;

        /// <summary>Tier-ups of this mission.</summary>
        public int TierUpCount { get; set; } = 0;

        /// <summary>When the mission was created (UTC).</summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When the latest run started (UTC), or null.</summary>
        public DateTime? StartedUtc { get; set; } = null;

        /// <summary>When the stage ended (UTC), or null.</summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>Branch, or null.</summary>
        public string? BranchName { get; set; } = null;

        /// <summary>Commit, or null.</summary>
        public string? CommitHash { get; set; } = null;

        /// <summary>Pull request, or null.</summary>
        public string? PrUrl { get; set; } = null;

        /// <summary>Whether the landing waits for somebody who may allow it.</summary>
        public bool LandingHeld { get; set; } = false;

        /// <summary>Why it failed, at most 500 characters, or null.</summary>
        public string? FailureReason { get; set; } = null;

        /// <summary>Kind of failure, or null.</summary>
        public MissionFailureKindEnum? FailureKind { get; set; } = null;

        /// <summary>Black box entry, or null.</summary>
        public string? BlackBoxEntryId { get; set; } = null;

        /// <summary>The newest runs, oldest first. A stage that has not started has one run without times.</summary>
        [CollectionBound(MissionFlowLimits.MaxRuns)]
        public List<MissionFlowRun> Runs { get; set; } = new List<MissionFlowRun>();

        /// <summary>How many runs there were, listed or not.</summary>
        public int RunCount { get; set; } = 0;

        /// <summary>Tokens of all runs, or null when none were recorded.</summary>
        public MissionFlowUsage? Usage { get; set; } = null;

        /// <summary>Size of the change on the branch after this stage, or null when no diff was recorded.</summary>
        public MissionFlowDiff? Diff { get; set; } = null;

        /// <summary>Kind of the latest submission, or null when nothing was submitted.</summary>
        public StageSubmissionKindEnum? SubmissionKind { get; set; } = null;

        /// <summary>Summary of the latest submission, at most 500 characters, or null.</summary>
        public string? SubmissionSummary { get; set; } = null;

        /// <summary>Verdict of a reviewing stage, or null.</summary>
        public string? Verdict { get; set; } = null;

        /// <summary>Findings in the latest verdict or result, or null when nothing was submitted.</summary>
        public int? FindingCount { get; set; } = null;

        /// <summary>Slices in the latest plan, or null when no plan was submitted.</summary>
        public int? PlanMissionCount { get; set; } = null;

        /// <summary>Stored files attached to the mission.</summary>
        public int ArtifactCount { get; set; } = 0;

        #endregion
    }
}
