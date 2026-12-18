namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The record of one apply of an organization manifest: who applied it, what each step did and how a revert undoes it.
    /// </summary>
    public class ManifestApply
    {
        /// <summary>
        /// Apply id (mfa_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ManifestApplyIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The person who applied it, or for whom the employee did.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// The employee that applied it, or null when a person did.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage of the run that applied it, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Name of the organization in the file, or null.
        /// </summary>
        public string? ManifestName { get; set; } = null;

        /// <summary>
        /// Format version of the file.
        /// </summary>
        public string ApiVersion { get; set; } = OrganizationManifest.CurrentApiVersion;

        /// <summary>
        /// SHA-256 of the text of the file.
        /// </summary>
        public string ManifestHash { get; set; } = "";

        /// <summary>
        /// Why it was applied, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public ManifestApplyStatusEnum Status { get; set; } = ManifestApplyStatusEnum.Applied;

        /// <summary>
        /// Steps in the order they ran.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxSteps, Reason = "At most 1,000 employees, each with a few steps and at most 32 authority asks, and 1,000 team connections")]
        public List<ManifestStep> Steps { get; set; } = new List<ManifestStep>();

        /// <summary>
        /// What a person still has to provide, in order.
        /// </summary>
        [CollectionBound(OrganizationManifest.MaxSteps, Reason = "At most 1,000 employees, each with a few steps and at most 32 authority asks, and 1,000 team connections")]
        public List<ManifestChecklistItem> Checklist { get; set; } = new List<ManifestChecklistItem>();

        /// <summary>
        /// Proposal in Needs You that holds the steps the caller could not do, or null.
        /// </summary>
        public string? ProposalId { get; set; } = null;

        /// <summary>
        /// When it was applied.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was reverted, or null.
        /// </summary>
        public DateTime? RevertedUtc { get; set; } = null;

        /// <summary>
        /// The person who reverted it, or null.
        /// </summary>
        public string? RevertedByUserId { get; set; } = null;

        /// <summary>
        /// Why it was reverted, or null.
        /// </summary>
        public string? RevertReason { get; set; } = null;
    }
}
