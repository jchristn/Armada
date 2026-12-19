namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// An account of Teams.
    /// </summary>
    internal sealed class TeamsAccount
    {
        /// <summary>Id. One of a bot starts with 28:.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; } = null;

        /// <summary>Name.</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; } = null;

        /// <summary>user or bot.</summary>
        [JsonPropertyName("role")]
        public string? Role { get; set; } = null;
    }
}
