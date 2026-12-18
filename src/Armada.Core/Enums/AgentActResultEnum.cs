namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How an agent's call ended.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AgentActResultEnum
    {
        /// <summary>It was begun and no end was recorded: it is running, or the Admiral stopped during it.</summary>
        Started,

        /// <summary>It was done.</summary>
        Succeeded,

        /// <summary>It was begun and failed.</summary>
        Failed,

        /// <summary>It was never begun, because it was refused or waits for an approval.</summary>
        NotPerformed
    }
}
