namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// An attachment.
    /// </summary>
    internal sealed class TeamsAttachment
    {
        /// <summary>Its type.</summary>
        [JsonPropertyName("contentType")]
        public string? ContentType { get; set; } = null;

        /// <summary>The card.</summary>
        [JsonPropertyName("content")]
        public object? Content { get; set; } = null;
    }
}
