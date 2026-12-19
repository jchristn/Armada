namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A channel.
    /// </summary>
    internal sealed class SlackChannel
    {
        /// <summary>Id.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; } = null;

        /// <summary>Name.</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; } = null;

        /// <summary>Whether another organization shares it.</summary>
        [JsonPropertyName("is_ext_shared")]
        public bool? IsExtShared { get; set; } = null;
    }
}
