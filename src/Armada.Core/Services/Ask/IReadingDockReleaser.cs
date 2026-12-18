namespace Armada.Core.Services.Ask
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Gives back the reading dock of a conversation on a vessel (AG-3.13) when the conversation is archived or deleted.
    /// </summary>
    public interface IReadingDockReleaser
    {
        /// <summary>
        /// Reclaim the conversation's reading dock, if it has one, and forget it.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="reason">Why, for the log.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a dock was reclaimed.</returns>
        Task<bool> ReleaseAsync(Conversation conversation, string reason, CancellationToken token = default);
    }
}
