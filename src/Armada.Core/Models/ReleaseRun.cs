namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The pipeline of one release (AG-8.10): the stage it is in, what it was approved for and what it built.
    /// </summary>
    public class ReleaseRun
    {
        /// <summary>
        /// The release (<c>rel_</c>).
        /// </summary>
        public string ReleaseId { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The person it runs for.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// The vessel.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// The lineage its missions run on.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The Harbor it is built and published on (<c>hbr_</c>), or null for the Admiral's own computer.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// The employee that prepares and publishes. It holds the Release duty.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The employee that verifies. It is another one.
        /// </summary>
        public string? VerifierEmployeeId { get; set; } = null;

        /// <summary>
        /// The stage it is in.
        /// </summary>
        public ReleaseStageEnum Stage { get; set; } = ReleaseStageEnum.Prepare;

        /// <summary>
        /// Whether it moves.
        /// </summary>
        public ReleaseRunStateEnum State { get; set; } = ReleaseRunStateEnum.Running;

        /// <summary>
        /// Whether it stops before the push.
        /// </summary>
        public bool DryRun { get; set; } = false;

        /// <summary>
        /// The branch Armada builds on.
        /// </summary>
        public string? BranchName { get; set; } = null;

        /// <summary>
        /// The commit the version was approved for.
        /// </summary>
        public string? BaseCommit { get; set; } = null;

        /// <summary>
        /// The commit that was built, with the approved version in its version locations.
        /// </summary>
        public string? ReleaseCommit { get; set; } = null;

        /// <summary>
        /// The commit the Judge passed.
        /// </summary>
        public string? VerifiedCommit { get; set; } = null;

        /// <summary>
        /// Hash of the changes since the last release.
        /// </summary>
        public string? ChangeSetHash { get; set; } = null;

        /// <summary>
        /// Tag of the last release.
        /// </summary>
        public string? PreviousTag { get; set; } = null;

        /// <summary>
        /// Version of the last release.
        /// </summary>
        public string? PreviousVersion { get; set; } = null;

        /// <summary>
        /// The version proposed.
        /// </summary>
        public string? ProposedVersion { get; set; } = null;

        /// <summary>
        /// Why that version.
        /// </summary>
        public string? ProposalReason { get; set; } = null;

        /// <summary>
        /// The version a person approved.
        /// </summary>
        public string? ApprovedVersion { get; set; } = null;

        /// <summary>
        /// Who approved it.
        /// </summary>
        public string? ApprovedByUserId { get; set; } = null;

        /// <summary>
        /// The approval that is open or was answered.
        /// </summary>
        public string? ApprovalId { get; set; } = null;

        /// <summary>
        /// The Prepare mission.
        /// </summary>
        public string? PrepareMissionId { get; set; } = null;

        /// <summary>
        /// The Verify mission.
        /// </summary>
        public string? VerifyMissionId { get; set; } = null;

        /// <summary>
        /// The Publish mission.
        /// </summary>
        public string? PublishMissionId { get; set; } = null;

        /// <summary>
        /// The registry the Publish mission pushes to. One mission pushes to one registry.
        /// </summary>
        public string? PublishRegistryId { get; set; } = null;

        /// <summary>
        /// When the present stage was entered.
        /// </summary>
        public DateTime? StageEnteredUtc { get; set; } = null;

        /// <summary>
        /// How many Publish missions were started for that registry.
        /// </summary>
        public int PublishAttempts { get; set; } = 0;

        /// <summary>
        /// Whether a person let the release go on although a registry holds what cannot be told apart.
        /// </summary>
        public bool PublishConsent { get; set; } = false;

        /// <summary>
        /// How often the registries were asked.
        /// </summary>
        public int ConfirmAttempts { get; set; } = 0;

        /// <summary>
        /// When it is looked at again.
        /// </summary>
        public DateTime? NextCheckUtc { get; set; } = null;

        /// <summary>
        /// The condition that does not hold.
        /// </summary>
        public ReleaseConditionEnum? BlockedCondition { get; set; } = null;

        /// <summary>
        /// What stopped it, or what it waits for.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// When the tag was pushed.
        /// </summary>
        public DateTime? TagPushedUtc { get; set; } = null;

        /// <summary>
        /// When it started.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it ended.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>
        /// What it builds and where each package goes.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ReleasePackage> Packages { get; set; } = new List<ReleasePackage>();
    }
}
