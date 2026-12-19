namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The account or the channel of a click.
    /// </summary>
    internal sealed class SlackReference
    {
        /// <summary>Its id.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; } = null;
    }
}
