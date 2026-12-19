namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a release would do (AG-8.14). It changes nothing.
    /// </summary>
    public class ReleasePreview
    {
        /// <summary>
        /// The vessel.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// The release, when one is under way.
        /// </summary>
        public string? ReleaseId { get; set; } = null;

        /// <summary>
        /// The Harbor it would run on (<c>hbr_</c>), or null for the Admiral's own computer.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// The employee that would publish.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The employee that would verify.
        /// </summary>
        public string? VerifierEmployeeId { get; set; } = null;

        /// <summary>
        /// The tag.
        /// </summary>
        public string? TagName { get; set; } = null;

        /// <summary>
        /// Whether a package is published for the first time.
        /// </summary>
        public bool FirstRelease { get; set; } = false;

        /// <summary>
        /// What cannot be undone.
        /// </summary>
        public string PermanenceNote { get; set; } = "";

        /// <summary>
        /// What holds against the captain that gets the key.
        /// </summary>
        public string Containment { get; set; } = "";

        /// <summary>
        /// Whether nothing is missing.
        /// </summary>
        public bool Ready { get; set; } = false;

        /// <summary>
        /// The commands that would run.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ReleaseCommandPreview> Commands { get; set; } = new List<ReleaseCommandPreview>();

        /// <summary>
        /// The packages and the registries they go to.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ReleaseApprovalLine> Packages { get; set; } = new List<ReleaseApprovalLine>();

        /// <summary>
        /// The files that would change.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ReleaseApprovalLine> Files { get; set; } = new List<ReleaseApprovalLine>();

        /// <summary>
        /// The secrets that would be delivered, by name.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ReleaseSecretPreview> Secrets { get; set; } = new List<ReleaseSecretPreview>();

        /// <summary>
        /// What must hold and whether it does.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ReleaseConditionResult> Conditions { get; set; } = new List<ReleaseConditionResult>();

        /// <summary>
        /// The repositories that would get update work.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<ReleaseDependent> Dependents { get; set; } = new List<ReleaseDependent>();

        /// <summary>
        /// The version proposed, or null when the repository could not be read.
        /// </summary>
        public ReleaseProposal? Proposal { get; set; } = null;
    }
}
