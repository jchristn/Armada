namespace Armada.Core.Services.Pricing
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One Weathertop rate version: the prices in effect from <see cref="EffectiveFrom"/> (inclusive, null means since the
    /// earliest record) to <see cref="EffectiveTo"/> (exclusive, null means still in effect).
    /// </summary>
    public class WeathertopRateVersion
    {
        #region Public-Members

        /// <summary>
        /// First day the version applies (yyyy-MM-dd), or null for no lower bound.
        /// </summary>
        [JsonPropertyName("effective_from")]
        public string? EffectiveFrom { get; set; } = null;

        /// <summary>
        /// First day the version no longer applies (yyyy-MM-dd), or null for no upper bound.
        /// </summary>
        [JsonPropertyName("effective_to")]
        public string? EffectiveTo { get; set; } = null;

        /// <summary>
        /// Version status, for example current or superseded.
        /// </summary>
        [JsonPropertyName("status")]
        public string? Status { get; set; } = null;

        /// <summary>
        /// How the version was established, for example observed or secondary.
        /// </summary>
        [JsonPropertyName("basis")]
        public string? Basis { get; set; } = null;

        /// <summary>
        /// Standard prices, one per billable dimension. Variants (batch, regional) are not used.
        /// </summary>
        [JsonPropertyName("prices")]
        public List<WeathertopPriceComponent> Prices { get; set; } = new List<WeathertopPriceComponent>();

        #endregion
    }
}
