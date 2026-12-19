namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a propagation stands (AG-8.16).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PropagationStateEnum
    {
        /// <summary>Its batches are being worked through.</summary>
        Open,

        /// <summary>Every update finished, failed or was left for a person.</summary>
        Completed
    }
}
