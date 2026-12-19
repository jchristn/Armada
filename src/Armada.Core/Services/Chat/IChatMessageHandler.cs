namespace Armada.Core.Services.Chat
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// What a message means in a channel of one kind of link. <see cref="ChatIntake"/> has stored the event and takes it once;
    /// the handler sets its state, its note and what it became, and <see cref="ChatIntake"/> stores that.
    /// </summary>
    public interface IChatMessageHandler
    {
        /// <summary>
        /// Handle a message.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="link">The link of the channel.</param>
        /// <param name="chatEvent">The message. Its text is from outside unless a speaker is given.</param>
        /// <param name="speaker">The person of Armada who wrote it, or null for somebody from outside.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task HandleAsync(ChatConnection connection, ChatLink link, ChatEvent chatEvent, ChatSpeaker? speaker, CancellationToken token = default);
    }
}
