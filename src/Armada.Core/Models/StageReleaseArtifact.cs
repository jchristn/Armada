namespace Armada.Core.Models
{
    using System.ComponentModel;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One artifact of a release submission (AG-8.10).
    /// </summary>
    public class StageReleaseArtifact
    {
        /// <summary>
        /// The file.
        /// </summary>
        [JsonPropertyName("fileName")]
        [Required]
        [Description("File name of the artifact.")]
        public string FileName { get; set; } = "";

        /// <summary>
        /// SHA-256 of the file.
        /// </summary>
        [JsonPropertyName("sha256")]
        [Required]
        [Description("SHA-256 of the file, in hexadecimal.")]
        public string Sha256 { get; set; } = "";

        /// <summary>
        /// The registry, by name or id.
        /// </summary>
        [JsonPropertyName("registry")]
        [Description("The registry it was pushed to, by name or id.")]
        public string? Registry { get; set; } = null;

        /// <summary>
        /// Where it can be seen.
        /// </summary>
        [JsonPropertyName("url")]
        [Description("The http or https address it can be seen at.")]
        public string? Url { get; set; } = null;
    }
}
