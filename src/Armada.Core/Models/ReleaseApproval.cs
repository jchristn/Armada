namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a person approves about a release (AG-8.11, AG-8.15): the version before a publish, or a withdrawal after one.
    /// </summary>
    public class ReleaseApproval
    {
        /// <summary>
        /// Id (<c>rap_</c>).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ReleaseApprovalIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The release.
        /// </summary>
        public string ReleaseId { get; set; } = "";

        /// <summary>
        /// The vessel.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// The lineage the approval is bound to.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// What is asked.
        /// </summary>
        public ReleaseApprovalKindEnum Kind { get; set; } = ReleaseApprovalKindEnum.Version;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public ReleaseApprovalStateEnum State { get; set; } = ReleaseApprovalStateEnum.Open;

        /// <summary>
        /// The version released last.
        /// </summary>
        public string? CurrentVersion { get; set; } = null;

        /// <summary>
        /// The version proposed, or the published version to withdraw.
        /// </summary>
        public string? ProposedVersion { get; set; } = null;

        /// <summary>
        /// How far the proposed version moves.
        /// </summary>
        public VersionBumpEnum? ProposedBump { get; set; } = null;

        /// <summary>
        /// Why that version, or why the withdrawal.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The commit the approval is bound to.
        /// </summary>
        public string? CommitHash { get; set; } = null;

        /// <summary>
        /// Hash of the changes the approval is bound to.
        /// </summary>
        public string? ChangeSetHash { get; set; } = null;

        /// <summary>
        /// Whether a package is published for the first time.
        /// </summary>
        public bool FirstRelease { get; set; } = false;

        /// <summary>
        /// What cannot be undone, for the registries of this release.
        /// </summary>
        public string? PermanenceNote { get; set; } = null;

        /// <summary>
        /// The person it was asked for.
        /// </summary>
        public string? RequestedByUserId { get; set; } = null;

        /// <summary>
        /// The employee that proposed it.
        /// </summary>
        public string? RequestedByEmployeeId { get; set; } = null;

        /// <summary>
        /// The version the person picked or typed.
        /// </summary>
        public string? ApprovedVersion { get; set; } = null;

        /// <summary>
        /// The person who answered.
        /// </summary>
        public string? AnsweredByUserId { get; set; } = null;

        /// <summary>
        /// When it was answered.
        /// </summary>
        public DateTime? AnsweredUtc { get; set; } = null;

        /// <summary>
        /// What the person wrote.
        /// </summary>
        public string? Comment { get; set; } = null;

        /// <summary>
        /// When it was asked.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The alternatives, the changes, the packages, the files and the notes.
        /// </summary>
        [CollectionBound(ReleaseApproval.MaxLines)]
        public List<ReleaseApprovalLine> Lines { get; set; } = new List<ReleaseApprovalLine>();

        /// <summary>
        /// Most lines one approval keeps.
        /// </summary>
        public const int MaxLines = 400;
    }
}
