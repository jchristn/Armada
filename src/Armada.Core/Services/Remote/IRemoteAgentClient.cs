namespace Armada.Core.Services.Remote
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// How Armada talks to the agent behind a remote employee: fetch and check its Agent Card, and send it one task and
    /// follow it to its end. The server implements it on Voltaic, under the outbound address policy.
    /// </summary>
    public interface IRemoteAgentClient
    {
        /// <summary>
        /// Fetch the Agent Card under an endpoint and check its signature when it has one.
        /// </summary>
        /// <param name="tenantId">Tenant whose outbound policy applies.</param>
        /// <param name="endpoint">Base URL of the agent.</param>
        /// <param name="previousETag">Entity tag of the card held now, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was found.</returns>
        Task<RemoteCardCheck> FetchCardAsync(string? tenantId, string endpoint, string? previousETag, CancellationToken token);

        /// <summary>
        /// Send one task to the agent and follow it by stream or polling until it ends, the timeout passes, or the token is
        /// cancelled; a task that has not ended then is cancelled at the agent.
        /// </summary>
        /// <param name="agent">The agent.</param>
        /// <param name="credential">The credential to send it, or null.</param>
        /// <param name="work">The work.</param>
        /// <param name="onAccepted">Called once with the agent's ids when it accepted the task, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How it ended.</returns>
        Task<RemoteRunResult> RunAsync(RemoteAgent agent, string? credential, RemoteWorkRequest work, System.Func<RemoteRunResult, Task>? onAccepted, CancellationToken token);
    }
}
