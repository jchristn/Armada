namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The version proposed for a release, with what it rests on (AG-8.11).
    /// </summary>
    public class ReleaseProposal
    {
        /// <summary>
        /// The version released last.
        /// </summary>
        public string? CurrentVersion { get; set; } = null;

        /// <summary>
        /// Its tag.
        /// </summary>
        public string? PreviousTag { get; set; } = null;

        /// <summary>
        /// The version proposed.
        /// </summary>
        public string Version { get; set; } = "";

        /// <summary>
        /// How far it moves.
        /// </summary>
        public VersionBumpEnum Bump { get; set; } = VersionBumpEnum.Patch;

        /// <summary>
        /// Why.
        /// </summary>
        public string Reason { get; set; } = "";

        /// <summary>
        /// The commit it was made for.
        /// </summary>
        public string CommitHash { get; set; } = "";

        /// <summary>
        /// Hash of the changes.
        /// </summary>
        public string ChangeSetHash { get; set; } = "";

        /// <summary>
        /// How many changes there are.
        /// </summary>
        public int TotalChanges { get; set; } = 0;

        /// <summary>
        /// Patch, minor and major, each with the reason it would apply.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ReleaseApprovalLine> Alternatives { get; set; } = new List<ReleaseApprovalLine>();

        /// <summary>
        /// The changes, newest first.
        /// </summary>
        [CollectionBound(ReleaseApproval.MaxLines)]
        public List<ReleaseChange> Changes { get; set; } = new List<ReleaseChange>();
    }
}
