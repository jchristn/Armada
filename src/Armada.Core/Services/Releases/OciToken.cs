namespace Armada.Core.Services.Releases
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The token a container registry hands out for one repository.
    /// </summary>
    internal sealed class OciToken
    {
        /// <summary>
        /// The token.
        /// </summary>
        public string? Token { get; set; } = null;

        /// <summary>
        /// The same under its newer name.
        /// </summary>
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; } = null;
    }
}
