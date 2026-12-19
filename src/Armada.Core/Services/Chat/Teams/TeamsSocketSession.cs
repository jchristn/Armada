namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// One socket Microsoft allows.
    /// </summary>
    internal sealed class TeamsSocketSession
    {
        /// <summary>Where it is opened.</summary>
        [JsonPropertyName("url")]
        public string? Url { get; set; } = null;

        /// <summary>Opens this one socket.</summary>
        [JsonPropertyName("accessToken")]
        public string? AccessToken { get; set; } = null;

        /// <summary>Seconds until it closes.</summary>
        [JsonPropertyName("expiresIn")]
        public int? ExpiresIn { get; set; } = null;

        /// <summary>1.</summary>
        [JsonPropertyName("protocolVersion")]
        public int? ProtocolVersion { get; set; } = null;
    }
}
