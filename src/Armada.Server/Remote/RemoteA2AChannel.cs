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
    internal sealed class RemoteA2AChannel : IDisposable
    {
        private readonly A2AClient? _JsonRpc;
        private readonly A2AHttpJsonClient? _HttpJson;

        internal RemoteA2AChannel(A2AClient jsonRpc)
        {
            _JsonRpc = jsonRpc ?? throw new ArgumentNullException(nameof(jsonRpc));
        }

        internal RemoteA2AChannel(A2AHttpJsonClient httpJson)
        {
            _HttpJson = httpJson ?? throw new ArgumentNullException(nameof(httpJson));
        }

        internal Task<SendMessageResponse> SendAsync(SendMessageRequest request, CancellationToken token)
        {
            return _JsonRpc != null ? _JsonRpc.SendMessageAsync(request, token) : _HttpJson!.SendMessageAsync(request, token);
        }

        internal IAsyncEnumerable<StreamResponse> StreamAsync(SendMessageRequest request, CancellationToken token)
        {
            return _JsonRpc != null ? _JsonRpc.SendStreamingMessageAsync(request, token) : _HttpJson!.SendStreamingMessageAsync(request, token);
        }

        internal Task<Voltaic.A2A.AgentTask> GetAsync(string taskId, CancellationToken token)
        {
            GetTaskRequest request = new GetTaskRequest { Id = taskId };
            return _JsonRpc != null ? _JsonRpc.GetTaskAsync(request, token) : _HttpJson!.GetTaskAsync(request, token);
        }

        internal Task<Voltaic.A2A.AgentTask> CancelAsync(string taskId, CancellationToken token)
        {
            CancelTaskRequest request = new CancelTaskRequest { Id = taskId };
            return _JsonRpc != null ? _JsonRpc.CancelTaskAsync(request, token) : _HttpJson!.CancelTaskAsync(request, token);
        }

        public void Dispose()
        {
            _JsonRpc?.Dispose();
            _HttpJson?.Dispose();
        }
    }
}
