namespace Armada.Core.Services.Releases
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The name and version in an npm package's own file.
    /// </summary>
    internal sealed class NpmPackageFile
    {
        /// <summary>
        /// Name.
        /// </summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; } = null;

        /// <summary>
        /// Version.
        /// </summary>
        [JsonPropertyName("version")]
        public string? Version { get; set; } = null;
    }
}
