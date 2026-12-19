namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A message to send.
    /// </summary>
    public class MessageSendRequest
    {
        /// <summary>
        /// Employees, by ID, name or handle. Leave it out in a reply to answer everybody else in the thread.
        /// </summary>
        [CollectionBound(AgentMessageService.MaxRecipients, Reason = "AgentMessageService refuses more")]
        public List<string>? To { get; set; } = null;

        /// <summary>
        /// The thread it answers. Null starts a new one.
        /// </summary>
        public string? MessageThreadId { get; set; } = null;

        /// <summary>
        /// Subject of a new thread. Defaults to the first line of the body.
        /// </summary>
        public string? Subject { get; set; } = null;

        /// <summary>
        /// The text, at most 16000 characters.
        /// </summary>
        public string? Body { get; set; } = null;

        /// <summary>
        /// Urgent wakes the recipients.
        /// </summary>
        public InboxUrgencyEnum Urgency { get; set; } = InboxUrgencyEnum.Normal;
    }
}
