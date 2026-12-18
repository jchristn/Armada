namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Finished work whose landing waits for someone who may allow it, with what that person needs to decide.
    /// </summary>
    public sealed class LandingProposal
    {
        /// <summary>
        /// Mission whose work waits.
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// Title of the mission.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Tenant of the mission, or null.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Person the work runs for, or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Voyage of the mission, or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Vessel of the mission, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Lineage of the mission, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Employee that asked for the work, or null.
        /// </summary>
        public string? RequestedByEmployeeId { get; set; } = null;

        /// <summary>
        /// How the work lands once it is allowed.
        /// </summary>
        public LandingModeEnum LandingMode { get; set; } = LandingModeEnum.MergeAndPush;

        /// <summary>
        /// The authority that is missing: Land or OpenPullRequest.
        /// </summary>
        public AuthorityKindEnum MissingKind { get; set; } = AuthorityKindEnum.Land;

        /// <summary>
        /// Branch that holds the work, or null.
        /// </summary>
        public string? BranchName { get; set; } = null;

        /// <summary>
        /// Branch the work lands on, or null.
        /// </summary>
        public string? TargetBranch { get; set; } = null;

        /// <summary>
        /// Commit that the diff shows, or null.
        /// </summary>
        public string? CommitHash { get; set; } = null;

        /// <summary>
        /// When the run that produced the work started, or null. A later run needs a proposal of its own.
        /// </summary>
        public DateTime? RunStartedUtc { get; set; } = null;

        /// <summary>
        /// The managers and people who may allow it, nearest manager first.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems, Reason = "The managers above one employee and the administrators of a tenant")]
        public List<AuthorityApprover> Approvers { get; set; } = new List<AuthorityApprover>();

        /// <summary>
        /// Files the work changes.
        /// </summary>
        public int FilesChanged { get; set; } = 0;

        /// <summary>
        /// Lines added.
        /// </summary>
        public int LinesAdded { get; set; } = 0;

        /// <summary>
        /// Lines removed.
        /// </summary>
        public int LinesRemoved { get; set; } = 0;

        /// <summary>
        /// The whole diff, or null when none was captured. It is left out of the stored event, where
        /// GET /api/v1/missions/{id}/diff serves it.
        /// </summary>
        [JsonIgnore]
        public string? Diff { get; set; } = null;
    }
}
