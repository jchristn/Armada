namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What waits for a person now.
    /// </summary>
    public class InboxBacklog
    {
        /// <summary>
        /// Items that wait.
        /// </summary>
        public long Items { get; set; } = 0;

        /// <summary>
        /// Since when the first of them waits, or null when nothing waits or it is not known.
        /// </summary>
        public DateTime? OldestUtc { get; set; } = null;

        /// <summary>
        /// Kind of that item (an InboxItemKinds value), or null.
        /// </summary>
        public string? OldestKind { get; set; } = null;
    }
}
