namespace Armada.Core.Services.Pricing
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// One Weathertop price: <see cref="Price"/> US dollars per <see cref="Per"/> units of <see cref="Dimension"/>.
    /// Long-context tiers are not read: Armada records per-mission totals, not the context size of each request.
    /// </summary>
    public class WeathertopPriceComponent
    {
        #region Public-Members

        /// <summary>
        /// Billable dimension, for example input_tokens, output_tokens or cache_read_tokens.
        /// </summary>
        [JsonPropertyName("dimension")]
        public string Dimension { get; set; } = string.Empty;

        /// <summary>
        /// Price key, for example input_mtok.
        /// </summary>
        [JsonPropertyName("price_key")]
        public string? PriceKey { get; set; } = null;

        /// <summary>
        /// Unit, for example tokens.
        /// </summary>
        [JsonPropertyName("unit")]
        public string? Unit { get; set; } = null;

        /// <summary>
        /// Number of units the price is for, for example 1000000.
        /// </summary>
        [JsonPropertyName("per")]
        public long Per { get; set; } = 0;

        /// <summary>
        /// Price in US dollars as a decimal string. Parsed as decimal, never as a floating point number.
        /// </summary>
        [JsonPropertyName("price")]
        public string Price { get; set; } = string.Empty;

        #endregion
    }
}
