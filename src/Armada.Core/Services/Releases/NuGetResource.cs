namespace Armada.Core.Services.Releases
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// One resource of a NuGet v3 feed.
    /// </summary>
    internal sealed class NuGetResource
    {
        /// <summary>
        /// Its address.
        /// </summary>
        [JsonPropertyName("@id")]
        public string? Id { get; set; } = null;

        /// <summary>
        /// Its type.
        /// </summary>
        [JsonPropertyName("@type")]
        public string? Type { get; set; } = null;
    }
}
