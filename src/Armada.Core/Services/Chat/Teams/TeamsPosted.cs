namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a post is answered with.
    /// </summary>
    internal sealed class TeamsPosted
    {
        /// <summary>Id of the message.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; } = null;
    }
}
