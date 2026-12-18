namespace Armada.Server.Ask
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Starts a turn of the executive behind a conversation, so that it goes on with what it was waiting for.
    /// </summary>
    public interface IExecutiveWake
    {
        /// <summary>
        /// Wake the executive of a conversation.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="note">What happened, for the executive to read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task WakeAsync(string conversationId, string note, CancellationToken token = default);
    }
}
