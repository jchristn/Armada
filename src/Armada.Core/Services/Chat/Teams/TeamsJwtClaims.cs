namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a signed token says.
    /// </summary>
    internal sealed class TeamsJwtClaims
    {
        /// <summary>Who signed it.</summary>
        [JsonPropertyName("iss")]
        public string? Iss { get; set; } = null;

        /// <summary>For which bot.</summary>
        [JsonPropertyName("aud")]
        public string? Aud { get; set; } = null;

        /// <summary>Until when it works.</summary>
        [JsonPropertyName("exp")]
        public long? Exp { get; set; } = null;

        /// <summary>From when it works.</summary>
        [JsonPropertyName("nbf")]
        public long? Nbf { get; set; } = null;

        /// <summary>The service the call is from.</summary>
        [JsonPropertyName("serviceurl")]
        public string? ServiceUrl { get; set; } = null;
    }
}
