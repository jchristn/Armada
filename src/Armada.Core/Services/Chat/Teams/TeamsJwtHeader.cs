namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The head of a signed token.
    /// </summary>
    internal sealed class TeamsJwtHeader
    {
        /// <summary>How it is signed.</summary>
        [JsonPropertyName("alg")]
        public string? Alg { get; set; } = null;

        /// <summary>The key.</summary>
        [JsonPropertyName("kid")]
        public string? Kid { get; set; } = null;
    }
}
