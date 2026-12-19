namespace Armada.Core.Services.Chat
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Takes what a connector receives.
    /// </summary>
    public interface IChatReceiver
    {
        /// <summary>
        /// The connection is open and receives.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task OnReadyAsync(CancellationToken token = default);

        /// <summary>
        /// Something arrived. It is stored when this returns, and not handled yet.
        /// </summary>
        /// <param name="incoming">What arrived.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task OnEventAsync(ChatIncoming incoming, CancellationToken token = default);
    }
}
