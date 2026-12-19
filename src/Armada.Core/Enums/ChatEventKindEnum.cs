namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What happened in a chat.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChatEventKindEnum
    {
        /// <summary>
        /// Somebody wrote a message.
        /// </summary>
        Message,

        /// <summary>
        /// A message was changed.
        /// </summary>
        Edited,

        /// <summary>
        /// A message was deleted.
        /// </summary>
        Deleted,

        /// <summary>
        /// Somebody clicked a button of a card.
        /// </summary>
        Action
    }
}
