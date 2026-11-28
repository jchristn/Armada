namespace Armada.Core.Services.Pricing
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// One Weathertop rate card: a provider's model and the rate version in effect.
    /// </summary>
    public class WeathertopRateCard
    {
        #region Public-Members

        /// <summary>
        /// Provider identifier, for example anthropic or openai.
        /// </summary>
        [JsonPropertyName("provider")]
        public string Provider { get; set; } = string.Empty;

        /// <summary>
        /// Model identifier, for example claude-sonnet-4-5.
        /// </summary>
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        /// <summary>
        /// Display name, when known.
        /// </summary>
        [JsonPropertyName("model_name")]
        public string? ModelName { get; set; } = null;

        /// <summary>
        /// Whether the provider deprecated the model.
        /// </summary>
        [JsonPropertyName("deprecated")]
        public bool Deprecated { get; set; } = false;

        /// <summary>
        /// Provider page the price was read from, when known.
        /// </summary>
        [JsonPropertyName("source_url")]
        public string? SourceUrl { get; set; } = null;

        /// <summary>
        /// The rate version in effect.
        /// </summary>
        [JsonPropertyName("version")]
        public WeathertopRateVersion? Version { get; set; } = null;

        #endregion
    }
}
