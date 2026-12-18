namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// An answer to a finding.
    /// </summary>
    public class FindingDisposeRequest
    {
        /// <summary>
        /// How it is answered.
        /// </summary>
        public FindingDispositionEnum? Disposition { get; set; } = null;

        /// <summary>
        /// Why. Required to reject, defer or mark a duplicate.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Commit that fixes it. Left out, the commit of the answering run is used when it has one.
        /// </summary>
        public string? CommitHash { get; set; } = null;

        /// <summary>
        /// Backlog objective that holds it when it is deferred (obj_). Left out, one is created.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// The finding that says the same (fnd_). Required for Duplicate.
        /// </summary>
        public string? DuplicateOfFindingId { get; set; } = null;
    }
}
