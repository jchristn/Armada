namespace Armada.Core.Services.Publishing
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The parts of a package.json that name packages.
    /// </summary>
    internal sealed class NpmManifest
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; } = null;

        [JsonPropertyName("version")]
        public string? Version { get; set; } = null;

        [JsonPropertyName("private")]
        public bool? Private { get; set; } = null;

        [JsonPropertyName("dependencies")]
        public Dictionary<string, string?>? Dependencies { get; set; } = null;

        [JsonPropertyName("devDependencies")]
        public Dictionary<string, string?>? DevDependencies { get; set; } = null;

        [JsonPropertyName("peerDependencies")]
        public Dictionary<string, string?>? PeerDependencies { get; set; } = null;

        [JsonPropertyName("optionalDependencies")]
        public Dictionary<string, string?>? OptionalDependencies { get; set; } = null;
    }
}
