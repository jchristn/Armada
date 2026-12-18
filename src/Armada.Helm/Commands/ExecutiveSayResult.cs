namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// What <c>armada executive say --json</c> prints.
    /// </summary>
    public sealed class ExecutiveSayResult
    {
        /// <summary>
        /// Conversation the message went to.
        /// </summary>
        public string ConversationId { get; set; } = "";

        /// <summary>
        /// The message that was sent.
        /// </summary>
        public string MessageId { get; set; } = "";

        /// <summary>
        /// The turn that answers it, or null while it waits.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Its place among the messages that wait, or null.
        /// </summary>
        public int? QueuePosition { get; set; } = null;

        /// <summary>
        /// With --follow: what followed the message, in order.
        /// </summary>
        public List<ConversationMessage>? Messages { get; set; } = null;
    }
}
