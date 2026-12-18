namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an item in an employee's inbox is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum InboxItemKindEnum
    {
        /// <summary>
        /// A person's message in a conversation.
        /// </summary>
        Message,

        /// <summary>
        /// A note of the server that wakes the employee, for example an answered permission prompt.
        /// </summary>
        Note,

        /// <summary>
        /// Work the employee started has ended.
        /// </summary>
        CompletionNotice
    }
}
