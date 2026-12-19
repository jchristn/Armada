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
        CompletionNotice,

        /// <summary>
        /// Work its manager or a person assigned to it.
        /// </summary>
        Assignment,

        /// <summary>
        /// A question another employee asked it that waits for its answer.
        /// </summary>
        ConsultTicket,

        /// <summary>
        /// A finding about its work, to read and dispose of.
        /// </summary>
        FindingNotice,

        /// <summary>
        /// Something an employee below it could not settle and passed up.
        /// </summary>
        Escalation,

        /// <summary>
        /// The answer to an escalation it raised.
        /// </summary>
        EscalationAnswer
    }
}
