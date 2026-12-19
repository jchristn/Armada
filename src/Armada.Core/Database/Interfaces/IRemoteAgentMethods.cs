namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the agents behind remote employees (AG-4.13, AG-4.14) and the remote side of agent tasks.
    /// </summary>
    public interface IRemoteAgentMethods
    {
        /// <summary>
        /// Store the agent of a remote employee.
        /// </summary>
        /// <param name="agent">Agent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The agent.</returns>
        Task<RemoteAgent> CreateAsync(RemoteAgent agent, CancellationToken token = default);

        /// <summary>
        /// Read the agent of an employee.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The agent or null.</returns>
        Task<RemoteAgent?> ReadAsync(string employeeId, CancellationToken token = default);

        /// <summary>
        /// Read the agent a peer announced at an endpoint.
        /// </summary>
        /// <param name="peerId">Peer id.</param>
        /// <param name="endpoint">Endpoint.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The agent or null.</returns>
        Task<RemoteAgent?> ReadAnnouncedAsync(string peerId, string endpoint, CancellationToken token = default);

        /// <summary>
        /// How many agents a peer announced that nobody has accepted, those of retired employees left out.
        /// </summary>
        /// <param name="peerId">Peer.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<int> CountDraftsAsync(string peerId, CancellationToken token = default);

        /// <summary>
        /// Write every field of an agent.
        /// </summary>
        /// <param name="agent">Agent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The agent.</returns>
        Task<RemoteAgent> UpdateAsync(RemoteAgent agent, CancellationToken token = default);

        /// <summary>
        /// Agents of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The agents.</returns>
        Task<List<RemoteAgent>> EnumerateAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// The remote agents whose changed Agent Card waits for a person, the latest change first.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The agents.</returns>
        Task<List<RemoteAgent>> EnumerateChangedCardsAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// Agents whose card is due for a fetch or whose announcement has lapsed.
        /// </summary>
        /// <param name="nowUtc">Now.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The agents.</returns>
        Task<List<RemoteAgent>> EnumerateDueAsync(DateTime nowUtc, int limit, CancellationToken token = default);

        /// <summary>
        /// Record the agent's ids of an agent task.
        /// </summary>
        /// <param name="taskId">Agent task id.</param>
        /// <param name="remoteTaskId">The agent's task id.</param>
        /// <param name="remoteContextId">The agent's context id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task SetRemoteTaskAsync(string taskId, string? remoteTaskId, string? remoteContextId, CancellationToken token = default);

        /// <summary>
        /// The context a peer named when it opened a lineage, or null when no peer did. Armada hands the work of that lineage
        /// on under the same context, so the agent that started the chain recognizes it when it comes back.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="lineageId">Lineage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The context id, or null.</returns>
        Task<string?> FindPeerContextAsync(string tenantId, string lineageId, CancellationToken token = default);

        /// <summary>
        /// The agent task Armada sent under a context, or null.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="contextId">The context, as Armada or the agent named it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The agent task id or null.</returns>
        Task<string?> FindSentTaskAsync(string tenantId, string contextId, CancellationToken token = default);

        /// <summary>
        /// Tasks of a mission sent to an employee that ended Failed because the agent could not be reached (their error starts with RemoteWorkMarks.NotReached).
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<int> CountUnreachedStageTasksAsync(string missionId, string employeeId, CancellationToken token = default);
    }
}
