namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where an escalation stands (AG-7.7).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum EscalationStateEnum
    {
        /// <summary>It waits for an answer.</summary>
        Open,

        /// <summary>It was answered, and the answer went back down.</summary>
        Answered,

        /// <summary>The work that raised it ended before anyone answered.</summary>
        Cancelled
    }
}
