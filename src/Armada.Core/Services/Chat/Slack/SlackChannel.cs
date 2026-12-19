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

        /// <summary>Whether the app is in it.</summary>
        [JsonPropertyName("is_member")]
        public bool? IsMember { get; set; } = null;

        /// <summary>Whether it is closed.</summary>
        [JsonPropertyName("is_archived")]
        public bool? IsArchived { get; set; } = null;
    }
}
