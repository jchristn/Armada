namespace Armada.Core.Models
{
    /// <summary>
    /// An artifact with a part of its content, as the tool get_artifact returns it (AG-6.9).
    /// </summary>
    public class ArtifactText
    {
        /// <summary>
        /// The record.
        /// </summary>
        public Artifact Artifact { get; set; } = new Artifact();

        /// <summary>
        /// The content when it is UTF-8 text, or null.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// The content in base64 when it is not text, or null.
        /// </summary>
        public string? ContentBase64 { get; set; } = null;

        /// <summary>
        /// Byte the part starts at.
        /// </summary>
        public long Offset { get; set; } = 0;

        /// <summary>
        /// Byte to ask for next, or null when this is the end.
        /// </summary>
        public long? NextOffset { get; set; } = null;
    }
}
