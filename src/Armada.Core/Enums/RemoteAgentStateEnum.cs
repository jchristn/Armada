namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether the agent behind a remote employee can be given work (AG-4.13, AG-4.14).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RemoteAgentStateEnum
    {
        /// <summary>
        /// A peer announced it and nobody has accepted it into a tree yet. It takes no work.
        /// </summary>
        Draft,

        /// <summary>
        /// Its card is accepted and the agent answered the last time it was asked.
        /// </summary>
        Available,

        /// <summary>
        /// Its Agent Card changed and a person has not accepted the change. It takes no work until then.
        /// </summary>
        CardChanged,

        /// <summary>
        /// The agent cannot be reached, or its announcement expired. It takes no work.
        /// </summary>
        Unavailable
    }
}
