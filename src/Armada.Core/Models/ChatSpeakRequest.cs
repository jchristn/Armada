namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;

    /// <summary>
    /// What an employee writes first in a linked channel (AG-16.6).
    /// </summary>
    public sealed class ChatSpeakRequest
    {
        /// <summary>
        /// The linked channel: the link's id (chl_ prefix), or the channel's name or id when that names one link.
        /// </summary>
        public string? Channel { get; set; } = null;

        /// <summary>
        /// The text, as Markdown.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// People to call by name: user ids or email addresses. Each must have linked an account.
        /// </summary>
        [CollectionBound(ChatVoice.MaxMentions, Reason = "ChatVoice refuses more")]
        public List<string>? Mention { get; set; } = null;

        /// <summary>
        /// Employees it is said to (AG-16.9), by id, name or handle. They get it as a message along their line, and what they answer
        /// is shown in the thread.
        /// </summary>
        [CollectionBound(AgentMessageService.MaxRecipients, Reason = "AgentMessageService refuses more")]
        public List<string>? To { get; set; } = null;

        /// <summary>
        /// An earlier post (cho_ prefix) whose thread it goes to, or null for a post of its own.
        /// </summary>
        public string? ReplyTo { get; set; } = null;

        /// <summary>
        /// The employee that a person lets speak, when the person approved its post. Ignored from an employee's own run.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;
    }
}
