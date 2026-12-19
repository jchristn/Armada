namespace Armada.Core.Services.Chat
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// One connection to a chat service (AG-16.2). There is one class per service and a scripted one for tests. A connector
    /// knows its provider's protocol and nothing of Armada's rules: who may post, what is handled once and what is tried again
    /// is decided by the callers. It throws <see cref="ChatConnectorException"/> for everything the provider refuses.
    /// </summary>
    public interface IChatConnector : IAsyncDisposable
    {
        /// <summary>
        /// Check the credentials and learn who Armada is at the provider.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The identity.</returns>
        Task<ChatIdentity> ConnectAsync(CancellationToken token = default);

        /// <summary>
        /// Receive until cancelled, and keep the connection open across what the provider does to it. Call
        /// <see cref="ConnectAsync"/> first.
        /// </summary>
        /// <param name="receiver">Takes what arrives. The provider is told that an event arrived only after it returned.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task that ends when cancelled, or fails when the connection broke.</returns>
        Task ReceiveAsync(IChatReceiver receiver, CancellationToken token = default);

        /// <summary>
        /// Post a message.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The provider's id of the message.</returns>
        Task<string> SendAsync(ChatOutgoing message, CancellationToken token = default);

        /// <summary>
        /// Replace the text of a message Armada posted.
        /// </summary>
        /// <param name="messageId">The provider's id of the message.</param>
        /// <param name="message">What it says now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateAsync(string messageId, ChatOutgoing message, CancellationToken token = default);

        /// <summary>
        /// Look up a channel.
        /// </summary>
        /// <param name="channelId">The provider's id of the channel, or <c>#name</c> where the provider looks names up (Slack).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The channel; null when the provider shows the app none of that id or name.</returns>
        /// <exception cref="ChatConnectorException">Thrown when the provider does not say, for example because the app may not ask.</exception>
        Task<ChatChannel?> FindChannelAsync(string channelId, CancellationToken token = default);

        /// <summary>
        /// The name people see for an account.
        /// </summary>
        /// <param name="accountId">The provider's id of the account.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The name; null when the provider knows no such account, or gives names only with a message.</returns>
        /// <exception cref="ChatConnectorException">Thrown when the provider does not say, for example because the app may not ask.</exception>
        Task<string?> FindNameAsync(string accountId, CancellationToken token = default);
    }
}
