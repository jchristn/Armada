namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// An artifact with its bytes (AG-6.9).
    /// </summary>
    public class ArtifactContent
    {
        /// <summary>
        /// The artifact.
        /// </summary>
        public Artifact Artifact { get; set; } = new Artifact();

        /// <summary>
        /// Its bytes.
        /// </summary>
        public byte[] Data { get; set; } = Array.Empty<byte>();
    }
}
