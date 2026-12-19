namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a delivery preference is about.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DeliveryPreferenceSubjectEnum
    {
        /// <summary>
        /// Every kind of one tier.
        /// </summary>
        Tier,

        /// <summary>
        /// One kind, which wins over its tier.
        /// </summary>
        Kind
    }
}
