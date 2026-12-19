namespace Armada.Server.Remote
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Voltaic.A2A;

    /// <summary>
    /// One A2A binding of an agent, JSON-RPC or HTTP+JSON. Voltaic's two clients share no interface, so this holds either.
    /// </summary>
    public sealed class RemoteA2AChannel : IDisposable
    {
        private readonly A2AClient? _JsonRpc;
        private readonly A2AHttpJsonClient? _HttpJson;

        /// <summary>
        /// Speak JSON-RPC.
        /// </summary>
        /// <param name="jsonRpc">Client.</param>
        /// <exception cref="ArgumentNullException">Thrown when jsonRpc is null.</exception>
        public RemoteA2AChannel(A2AClient jsonRpc)
        {
            _JsonRpc = jsonRpc ?? throw new ArgumentNullException(nameof(jsonRpc));
        }

        /// <summary>
        /// Speak HTTP+JSON.
        /// </summary>
        /// <param name="httpJson">Client.</param>
        /// <exception cref="ArgumentNullException">Thrown when httpJson is null.</exception>
        public RemoteA2AChannel(A2AHttpJsonClient httpJson)
        {
            _HttpJson = httpJson ?? throw new ArgumentNullException(nameof(httpJson));
        }

        /// <summary>
        /// Send a message.
        /// </summary>
        /// <param name="request">Message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task, or the message that answers it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        public Task<SendMessageResponse> SendAsync(SendMessageRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _JsonRpc != null ? _JsonRpc.SendMessageAsync(request, token) : _HttpJson!.SendMessageAsync(request, token);
        }

        /// <summary>
        /// Send a message and stream what becomes of it.
        /// </summary>
        /// <param name="request">Message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updates.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        public IAsyncEnumerable<StreamResponse> StreamAsync(SendMessageRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _JsonRpc != null ? _JsonRpc.SendStreamingMessageAsync(request, token) : _HttpJson!.SendStreamingMessageAsync(request, token);
        }

        /// <summary>
        /// Read a task.
        /// </summary>
        /// <param name="taskId">Task id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when taskId is null.</exception>
        public Task<Voltaic.A2A.AgentTask> GetAsync(string taskId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(taskId);
            GetTaskRequest request = new GetTaskRequest { Id = taskId };
            return _JsonRpc != null ? _JsonRpc.GetTaskAsync(request, token) : _HttpJson!.GetTaskAsync(request, token);
        }

        /// <summary>
        /// Cancel a task.
        /// </summary>
        /// <param name="taskId">Task id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when taskId is null.</exception>
        public Task<Voltaic.A2A.AgentTask> CancelAsync(string taskId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(taskId);
            CancelTaskRequest request = new CancelTaskRequest { Id = taskId };
            return _JsonRpc != null ? _JsonRpc.CancelTaskAsync(request, token) : _HttpJson!.CancelTaskAsync(request, token);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _JsonRpc?.Dispose();
            _HttpJson?.Dispose();
        }
    }
}
