namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where Armada is with an event of a chat.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChatEventStateEnum
    {
        /// <summary>
        /// Stored, and not handled yet.
        /// </summary>
        Received,

        /// <summary>
        /// Being handled. It is never handled a second time.
        /// </summary>
        Handling,

        /// <summary>
        /// It did what it asks for.
        /// </summary>
        Handled,

        /// <summary>
        /// It asks for nothing. Note says why.
        /// </summary>
        Ignored,

        /// <summary>
        /// It was not allowed. Note says why.
        /// </summary>
        Refused
    }
}
