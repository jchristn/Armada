namespace Armada.Server.Mcp
{
    /// <summary>
    /// Arguments of get_artifact.
    /// </summary>
    public class ArtifactGetArgs
    {
        /// <summary>
        /// Artifact id (atf_ prefix).
        /// </summary>
        public string ArtifactId { get; set; } = "";

        /// <summary>
        /// Byte to start at.
        /// </summary>
        public long Offset { get; set; } = 0;

        /// <summary>
        /// Most bytes to return.
        /// </summary>
        public int? MaxBytes { get; set; } = null;
    }
}
