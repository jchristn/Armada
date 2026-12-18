namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A message that waits for the executive's next turn.
    /// </summary>
    public class QueuedMessage
    {
        /// <summary>
        /// Inbox item that holds it (eib_ prefix).
        /// </summary>
        public string ItemId { get; set; } = String.Empty;

        /// <summary>
        /// The message (amg_ prefix).
        /// </summary>
        public string MessageId { get; set; } = String.Empty;

        /// <summary>
        /// Its place in the queue, counted from 1.
        /// </summary>
        public int Position { get; set; } = 1;

        /// <summary>
        /// When it arrived.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
