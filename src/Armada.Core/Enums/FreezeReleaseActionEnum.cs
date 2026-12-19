namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a person does with the freeze of a guard.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FreezeReleaseActionEnum
    {
        /// <summary>
        /// Release it, which allows as much again.
        /// </summary>
        Release,

        /// <summary>
        /// Close the lineage and cancel its work.
        /// </summary>
        CloseLineage
    }
}
