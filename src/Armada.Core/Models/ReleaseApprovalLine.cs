namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One line of a release approval (AG-8.11).
    /// </summary>
    public class ReleaseApprovalLine
    {
        /// <summary>
        /// The approval.
        /// </summary>
        public string ApprovalId { get; set; } = "";

        /// <summary>
        /// Order on the card.
        /// </summary>
        public int Ordinal { get; set; } = 0;

        /// <summary>
        /// What the line says.
        /// </summary>
        public ReleaseApprovalLineKindEnum Kind { get; set; } = ReleaseApprovalLineKindEnum.Note;

        /// <summary>
        /// The alternative version, the change, the package, the file or the sentence.
        /// </summary>
        public string Label { get; set; } = "";

        /// <summary>
        /// The reason of an alternative, the commit of a change, or the registry of a package.
        /// </summary>
        public string? Detail { get; set; } = null;

        /// <summary>
        /// How far an alternative moves, or the id of the registry.
        /// </summary>
        public string? Reference { get; set; } = null;
    }
}
