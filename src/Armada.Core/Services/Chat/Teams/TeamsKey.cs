namespace Armada.Core.Services.Chat.Teams
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A key.
    /// </summary>
    internal sealed class TeamsKey
    {
        /// <summary>RSA.</summary>
        [JsonPropertyName("kty")]
        public string? Kty { get; set; } = null;

        /// <summary>Id.</summary>
        [JsonPropertyName("kid")]
        public string? Kid { get; set; } = null;

        /// <summary>Modulus.</summary>
        [JsonPropertyName("n")]
        public string? N { get; set; } = null;

        /// <summary>Exponent.</summary>
        [JsonPropertyName("e")]
        public string? E { get; set; } = null;

        /// <summary>The channels it may sign for.</summary>
        [JsonPropertyName("endorsements")]
        public List<string>? Endorsements { get; set; } = null;
    }
}
