namespace Armada.Runtimes.Logins
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Antigravity's <c>antigravity-cli/antigravity-oauth-token</c> file (the shape Kameo verified on agy 1.5.7: an
    /// <c>auth_method</c> of <c>consumer</c> or <c>gcp</c> and a <c>token</c> object), read only to check an import's shape.
    /// Not thread safe.
    /// </summary>
    public sealed class AntigravityTokenDocument
    {
        /// <summary>
        /// Sign-in method.
        /// </summary>
        [JsonPropertyName("auth_method")]
        public string? AuthMethod { get; set; } = null;

        /// <summary>
        /// The token pair.
        /// </summary>
        [JsonPropertyName("token")]
        public AntigravityOAuthToken? Token { get; set; } = null;
    }
}
