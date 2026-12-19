namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a wake is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WakeStateEnum
    {
        /// <summary>
        /// A one-time wake that waits for its time, or for a freeze to end. It is written when it is asked for.
        /// </summary>
        Waiting,

        /// <summary>
        /// The row is written for its due instant and nothing has started yet. A takeover after a crash starts it.
        /// </summary>
        Claimed,

        /// <summary>
        /// Its turn was filed for the employee, or its dispatch was sent. It waits for the outcome.
        /// </summary>
        Running,

        /// <summary>
        /// It has its outcome.
        /// </summary>
        Ended
    }
}
