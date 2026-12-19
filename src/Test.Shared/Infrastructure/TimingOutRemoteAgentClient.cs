namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Remote;

    /// <summary>
    /// A client whose every call ends as HttpClient ends one that took too long: cancelled, though nobody asked to stop.
    /// </summary>
    public sealed class TimingOutRemoteAgentClient : IRemoteAgentClient
    {
        /// <summary>
        /// Card fetches asked for.
        /// </summary>
        public int Fetches { get; private set; } = 0;

        /// <inheritdoc />
        public Task<RemoteCardCheck> FetchCardAsync(string? tenantId, string endpoint, string? previousETag, CancellationToken token)
        {
            Fetches++;
            return Task.FromException<RemoteCardCheck>(new TaskCanceledException("The request timed out."));
        }

        /// <inheritdoc />
        public Task<RemoteRunResult> RunAsync(RemoteAgent agent, string? credential, RemoteWorkRequest work, Func<RemoteRunResult, Task>? onAccepted, CancellationToken token)
        {
            return Task.FromException<RemoteRunResult>(new TaskCanceledException("The request timed out."));
        }
    }
}
