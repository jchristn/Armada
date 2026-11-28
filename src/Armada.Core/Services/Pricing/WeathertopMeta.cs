namespace Armada.Core.Services.Pricing
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Weathertop response metadata.
    /// </summary>
    public class WeathertopMeta
    {
        #region Public-Members

        /// <summary>
        /// When Weathertop generated the response (ISO-8601).
        /// </summary>
        [JsonPropertyName("generated_at")]
        public string? GeneratedAt { get; set; } = null;

        #endregion
    }
}
