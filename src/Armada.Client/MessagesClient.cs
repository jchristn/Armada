namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Message API calls (<c>/api/v1/messages</c> and <c>/api/v1/message-threads</c>): what people and employees write to employees.
    /// </summary>
    public sealed class MessagesClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal MessagesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/messages: send a message to employees, or answer a thread.
        /// </summary>
        /// <param name="request">The message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The message, with its thread and recipients.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("sendMessage")]
        public Task<AgentMessage?> SendAsync(MessageSendRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<AgentMessage>("/api/v1/messages", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/messages/enumerate: one page of the messages the caller may see, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateMessages")]
        public Task<EnumerationResult<AgentMessage>?> EnumerateAsync(AgentMessageEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<AgentMessage>>("/api/v1/messages/enumerate", query ?? new AgentMessageEnumerateRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/message-threads/enumerate: one page of the threads the caller may see, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateMessageThreads")]
        public Task<EnumerationResult<MessageThread>?> EnumerateThreadsAsync(MessageThreadEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<MessageThread>>("/api/v1/message-threads/enumerate", query ?? new MessageThreadEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/message-threads/{id}: a thread with its messages, oldest first.
        /// </summary>
        /// <param name="id">Thread id (mth_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The thread.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getMessageThread")]
        public Task<MessageThreadDetail?> GetThreadAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<MessageThreadDetail>("/api/v1/message-threads/" + ArmadaQueryString.Escape(id), null, token);
        }

        #endregion
    }
}
