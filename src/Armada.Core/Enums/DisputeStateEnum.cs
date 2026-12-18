namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a dispute stands (AG-7.6).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DisputeStateEnum
    {
        /// <summary>It waits for a decision.</summary>
        Open,

        /// <summary>It was decided, and the decision binds both employees.</summary>
        Decided,

        /// <summary>The finding was settled or withdrawn before anyone decided.</summary>
        Cancelled
    }
}
