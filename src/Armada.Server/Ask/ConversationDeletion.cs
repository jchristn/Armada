namespace Armada.Server.Ask
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;

    /// <summary>
    /// The one way to delete a conversation for its owner: the running turn is cancelled first, then the conversation goes with
    /// everything it holds. The routes, the MCP tools and the deletion of a folder all use it.
    /// </summary>
    /// <remarks>Thread safety: stateless apart from injected services; safe for concurrent use.</remarks>
    public sealed class ConversationDeletion : IConversationRemover
    {
        private readonly ConversationService _Conversations;
        private readonly AskTurnCoordinator _Turns;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="conversations">Conversation service.</param>
        /// <param name="turns">Turn coordinator.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConversationDeletion(ConversationService conversations, AskTurnCoordinator turns)
        {
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Turns = turns ?? throw new ArgumentNullException(nameof(turns));
        }

        /// <inheritdoc />
        public async Task<bool> RemoveAsync(AuthContext auth, string conversationId, CancellationToken token = default)
        {
            if (_Turns.ActiveTurnId(conversationId) != null) await _Turns.CancelAsync(auth, conversationId, token).ConfigureAwait(false);
            return await _Conversations.DeleteConversationAsync(auth, conversationId, token).ConfigureAwait(false);
        }
    }
}
