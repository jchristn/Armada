namespace Armada.Core.Services.Ask
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Deletes one conversation of a person, stopping its running turn first.
    /// </summary>
    public interface IConversationRemover
    {
        /// <summary>
        /// Delete a conversation.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the conversation does not exist for the caller.</returns>
        Task<bool> RemoveAsync(AuthContext auth, string conversationId, CancellationToken token = default);
    }
}
