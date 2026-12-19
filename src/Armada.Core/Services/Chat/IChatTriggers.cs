namespace Armada.Core.Services.Chat
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The triggers of the kind Chat, as the intake of a chat sees them.
    /// </summary>
    public interface IChatTriggers
    {
        /// <summary>
        /// Whether a trigger that is on takes messages of a channel.
        /// </summary>
        /// <param name="link">The link of the channel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when one does.</returns>
        Task<bool> AnyAsync(ChatLink link, CancellationToken token = default);

        /// <summary>
        /// Give a message to the triggers of its channel. Each takes it once, however often it is given.
        /// </summary>
        /// <param name="link">The link of the channel.</param>
        /// <param name="message">The message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What they did.</returns>
        Task<ChatTriggerResult> FireAsync(ChatLink link, ChatEvent message, CancellationToken token = default);
    }
}
