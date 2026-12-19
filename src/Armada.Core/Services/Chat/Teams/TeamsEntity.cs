namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Something a text refers to.
    /// </summary>
    internal sealed class TeamsEntity
    {
        /// <summary>mention and others.</summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; } = null;

        /// <summary>How the text shows it.</summary>
        [JsonPropertyName("text")]
        public string? Text { get; set; } = null;

        /// <summary>Who is mentioned.</summary>
        [JsonPropertyName("mentioned")]
        public TeamsAccount? Mentioned { get; set; } = null;
    }
}
