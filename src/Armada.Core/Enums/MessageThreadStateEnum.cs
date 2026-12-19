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
        /// A guard holds it, because its two employees went back and forth with nothing new. A signed-in person who writes in it
        /// opens it again.
        /// </summary>
        Frozen,

        /// <summary>
        /// It is closed, by its size or with its work. Start a new thread to go on.
        /// </summary>
        Closed
    }
}
