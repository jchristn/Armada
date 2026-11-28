namespace Armada.Core.Services.Pricing
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Weathertop GET /v1/rates response: the rate cards in effect on <see cref="AsOf"/>.
    /// </summary>
    public class WeathertopRateCardList
    {
        #region Public-Members

        /// <summary>
        /// Date the rates are in effect on (yyyy-MM-dd).
        /// </summary>
        [JsonPropertyName("as_of")]
        public string? AsOf { get; set; } = null;

        /// <summary>
        /// Rate cards, one per provider and model.
        /// </summary>
        [JsonPropertyName("rates")]
        public List<WeathertopRateCard> Rates { get; set; } = new List<WeathertopRateCard>();

        /// <summary>
        /// Response metadata.
        /// </summary>
        [JsonPropertyName("meta")]
        public WeathertopMeta? Meta { get; set; } = null;

        #endregion
    }
}
