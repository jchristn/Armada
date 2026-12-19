namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Attach an artifact to something (AG-6.9).
    /// </summary>
    public class ArtifactAttachRequest
    {
        /// <summary>
        /// What it is attached to.
        /// </summary>
        public ArtifactAttachmentKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Id of the mission, turn, report, finding or A2A file part.
        /// </summary>
        public string? TargetId { get; set; } = null;
    }
}
