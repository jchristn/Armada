namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where the keys of Microsoft are.
    /// </summary>
    internal sealed class TeamsOpenId
    {
        /// <summary>The list of keys.</summary>
        [JsonPropertyName("jwks_uri")]
        public string? JwksUri { get; set; } = null;
    }
}
