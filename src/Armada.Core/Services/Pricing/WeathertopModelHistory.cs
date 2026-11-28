namespace Armada.Core.Services.Pricing
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Weathertop GET /v1/providers/{provider}/models/{model}/history response: every rate version, oldest first.
    /// </summary>
    public class WeathertopModelHistory
    {
        #region Public-Members

        /// <summary>
        /// Provider identifier.
        /// </summary>
        [JsonPropertyName("provider")]
        public string Provider { get; set; } = string.Empty;

        /// <summary>
        /// Model identifier.
        /// </summary>
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        /// <summary>
        /// Rate versions, oldest first.
        /// </summary>
        [JsonPropertyName("versions")]
        public List<WeathertopRateVersion> Versions { get; set; } = new List<WeathertopRateVersion>();

        #endregion
    }
}
