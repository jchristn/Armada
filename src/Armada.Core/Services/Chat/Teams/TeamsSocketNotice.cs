namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// SocketReady and SocketClosing.
    /// </summary>
    internal sealed class TeamsSocketNotice
    {
        /// <summary>The socket.</summary>
        [JsonPropertyName("connectionId")]
        public string? ConnectionId { get; set; } = null;

        /// <summary>Why it is closed.</summary>
        [JsonPropertyName("code")]
        public string? Code { get; set; } = null;

        /// <summary>Whether to open another.</summary>
        [JsonPropertyName("reconnect")]
        public bool? Reconnect { get; set; } = null;
    }
}
