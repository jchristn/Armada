namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// An access token.
    /// </summary>
    internal sealed class TeamsToken
    {
        /// <summary>Token.</summary>
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; } = null;

        /// <summary>Seconds it works.</summary>
        [JsonPropertyName("expires_in")]
        public int? ExpiresIn { get; set; } = null;

        /// <summary>Why there is none.</summary>
        [JsonPropertyName("error")]
        public string? Error { get; set; } = null;
    }
}
