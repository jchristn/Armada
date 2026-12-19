namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// What became of one finding.
    /// </summary>
    public class FindingOutcome
    {
        /// <summary>
        /// Finding id (fnd_).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// The lineage it was raised in.
        /// </summary>
        public string LineageId { get; set; } = "";

        /// <summary>
        /// Who raised it.
        /// </summary>
        public string? AuthorEmployeeId { get; set; } = null;

        /// <summary>
        /// Whose work it is about.
        /// </summary>
        public string? AddresseeEmployeeId { get; set; } = null;

        /// <summary>
        /// What the addressee did.
        /// </summary>
        public FindingOutcomeKindEnum Outcome { get; set; } = FindingOutcomeKindEnum.Open;

        /// <summary>
        /// Fixed, deferred, or decided for its author in a dispute.
        /// </summary>
        public bool Upheld { get; set; } = false;

        /// <summary>
        /// What it was about, in one line: the subject kind and the place, never text from outside Armada.
        /// </summary>
        public string Subject { get; set; } = "";
    }
}
