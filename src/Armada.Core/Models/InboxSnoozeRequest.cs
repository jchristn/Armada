namespace Armada.Core.Models
{
    /// <summary>
    /// Hides an inbox item from the caller for a while.
    /// </summary>
    public sealed class InboxSnoozeRequest
    {
        /// <summary>
        /// Minutes to hide it: 1 to 43200 (30 days), 1440 by default. 0 shows it again.
        /// </summary>
        public int Minutes { get; set; } = 1440;
    }
}
