namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether a message thread takes more messages.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum MessageThreadStateEnum
    {
        /// <summary>
        /// It takes messages.
        /// </summary>
        Open,

        /// <summary>
        /// It is closed, by its size or with its work. Start a new thread to go on.
        /// </summary>
        Closed
    }
}
