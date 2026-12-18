namespace Armada.Server.Ask
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a conversation is told about a turn that a stop of the Admiral cut off.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum QueueRecoveryEnum
    {
        /// <summary>
        /// Nothing: the reply is there, or the turn had not begun and another one answers.
        /// </summary>
        Nothing,

        /// <summary>
        /// That the answer was cut off and is not tried again.
        /// </summary>
        Explain,

        /// <summary>
        /// That the answer was cut off and another turn writes it again.
        /// </summary>
        Retried
    }
}
