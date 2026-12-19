namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Something named by its id.
    /// </summary>
    internal sealed class TeamsReference
    {
        /// <summary>Id.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; } = null;

        /// <summary>Name.</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; } = null;
    }
}
