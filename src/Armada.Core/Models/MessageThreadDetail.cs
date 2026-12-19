namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A thread with its messages, oldest first.
    /// </summary>
    public class MessageThreadDetail
    {
        /// <summary>
        /// The thread.
        /// </summary>
        public MessageThread Thread { get; set; } = new MessageThread();

        /// <summary>
        /// Its messages, at most 200, the latest when there are more.
        /// </summary>
        [CollectionBound(AgentMessageService.MaxThreadMessages, Reason = "The newest ones; the messages list holds the rest")]
        public List<AgentMessage> Messages { get; set; } = new List<AgentMessage>();
    }
}
