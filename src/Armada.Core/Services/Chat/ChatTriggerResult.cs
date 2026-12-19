namespace Armada.Core.Services.Chat
{
    /// <summary>
    /// What the triggers of a channel did with a message.
    /// </summary>
    public sealed class ChatTriggerResult
    {
        /// <summary>
        /// Whether one took it.
        /// </summary>
        public bool Any { get; set; } = false;

        /// <summary>
        /// Whether one that took it wakes the employee of the channel, which then needs no wake of its own for it.
        /// </summary>
        public bool WakesListener { get; set; } = false;
    }
}
