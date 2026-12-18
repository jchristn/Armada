namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a manifest apply stands.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ManifestApplyStatusEnum
    {
        /// <summary>
        /// Every step ran.
        /// </summary>
        Applied,

        /// <summary>
        /// Some steps ran and others were refused, failed or wait for a person.
        /// </summary>
        PartlyApplied,

        /// <summary>
        /// A revert undid every step that ran.
        /// </summary>
        Reverted,

        /// <summary>
        /// A revert undid some of the steps and left others, each with its reason.
        /// </summary>
        PartlyReverted
    }
}
