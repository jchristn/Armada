namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A file of a message. Only that it is there matters.
    /// </summary>
    internal sealed class SlackFile
    {
        /// <summary>Id.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; } = null;
    }
}
