namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations of the A2A binding (AG-4.4 to AG-4.11): how a task is reached over A2A, message claims, the
    /// messages and artifacts in a task's history, push notification configurations and deliveries, and card signing keys.
    /// </summary>
    public interface IA2AMethods
    {
        /// <summary>
        /// Store how a task is reached over A2A.
        /// </summary>
        /// <param name="binding">Binding.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task CreateBindingAsync(A2ATaskBinding binding, CancellationToken token = default);

        /// <summary>
        /// The binding of a protocol task id of one agent.
        /// </summary>
        /// <param name="agentId">Agent id.</param>
        /// <param name="protocolTaskId">Protocol task id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The binding, or null.</returns>
        Task<A2ATaskBinding?> ReadBindingAsync(string agentId, string protocolTaskId, CancellationToken token = default);

        /// <summary>
        /// The binding of a task record.
        /// </summary>
        /// <param name="taskId">Task id (tsk_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The binding, or null when the task was not made over A2A.</returns>
        Task<A2ATaskBinding?> ReadBindingByTaskAsync(string taskId, CancellationToken token = default);

        /// <summary>
        /// The bindings that wait on a proposal.
        /// </summary>
        /// <param name="proposalId">Proposal id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The bindings.</returns>
        Task<List<A2ATaskBinding>> EnumerateBindingsByProposalAsync(string proposalId, CancellationToken token = default);

        /// <summary>
        /// Store the announced state and the metadata of a binding. The proposal it waits on has its own write,
        /// <see cref="SetBindingProposalAsync"/>, because another part of the Admiral writes it at the same time.
        /// </summary>
        /// <param name="binding">Binding.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateBindingAsync(A2ATaskBinding binding, CancellationToken token = default);

        /// <summary>
        /// Store the proposal a binding waits on, and nothing else.
        /// </summary>
        /// <param name="taskId">Task id.</param>
        /// <param name="proposalId">The proposal, or null when it waits on none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetBindingProposalAsync(string taskId, string? proposalId, CancellationToken token = default);

        /// <summary>
        /// One page of bindings, newest first.
        /// </summary>
        /// <param name="query">Query.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<A2ATaskBindingPage> EnumerateBindingsAsync(A2ATaskBindingQuery query, CancellationToken token = default);

        /// <summary>
        /// Claim a message id for a task in one atomic step.
        /// </summary>
        /// <param name="claimKey">Key of the message: agent, principal and message id.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="protocolTaskId">The task the message belongs to.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when the claim was granted, otherwise the protocol task id of the first claim.</returns>
        Task<string?> ClaimMessageAsync(string claimKey, string? tenantId, string protocolTaskId, CancellationToken token = default);

        /// <summary>
        /// Give up a claim made for a task.
        /// </summary>
        /// <param name="claimKey">Key of the message.</param>
        /// <param name="protocolTaskId">The task the claim was made with.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task ReleaseMessageAsync(string claimKey, string protocolTaskId, CancellationToken token = default);

        /// <summary>
        /// Add a message or an artifact to a task's history.
        /// </summary>
        /// <param name="task">Task, for its id, tenant, state and turn.</param>
        /// <param name="kind">Message or Artifact.</param>
        /// <param name="text">The text it carries, for the history a person reads.</param>
        /// <param name="payload">The message or artifact as JSON.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AddPayloadEventAsync(AgentTask task, AgentTaskEventKindEnum kind, string? text, string payload, CancellationToken token = default);

        /// <summary>
        /// The messages and artifacts of a task, oldest first.
        /// </summary>
        /// <param name="taskId">Task id.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The steps.</returns>
        Task<List<AgentTaskEvent>> EnumeratePayloadEventsAsync(string taskId, int limit, CancellationToken token = default);

        /// <summary>
        /// Store a push notification configuration, replacing one with the same task and configuration id.
        /// </summary>
        /// <param name="record">Configuration.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SavePushConfigAsync(A2APushConfigRecord record, CancellationToken token = default);

        /// <summary>
        /// The push notification configurations of a task.
        /// </summary>
        /// <param name="agentId">Agent id.</param>
        /// <param name="protocolTaskId">Protocol task id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The configurations.</returns>
        Task<List<A2APushConfigRecord>> EnumeratePushConfigsAsync(string agentId, string protocolTaskId, CancellationToken token = default);

        /// <summary>
        /// Remove a push notification configuration.
        /// </summary>
        /// <param name="agentId">Agent id.</param>
        /// <param name="protocolTaskId">Protocol task id.</param>
        /// <param name="configId">Configuration id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeletePushConfigAsync(string agentId, string protocolTaskId, string configId, CancellationToken token = default);

        /// <summary>
        /// Log a delivery attempt.
        /// </summary>
        /// <param name="delivery">Attempt.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AddDeliveryAsync(A2APushDelivery delivery, CancellationToken token = default);

        /// <summary>
        /// The delivery attempts of a task, oldest first.
        /// </summary>
        /// <param name="agentId">Agent id.</param>
        /// <param name="protocolTaskId">Protocol task id.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The attempts.</returns>
        Task<List<A2APushDelivery>> EnumerateDeliveriesAsync(string agentId, string protocolTaskId, int limit, CancellationToken token = default);

        /// <summary>
        /// Store a new signing key.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task CreateSigningKeyAsync(A2ASigningKey key, CancellationToken token = default);

        /// <summary>
        /// The signing keys of a tenant, newest first.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The keys, private halves included.</returns>
        Task<List<A2ASigningKey>> EnumerateSigningKeysAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Store the state, end and retirement of a signing key.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateSigningKeyAsync(A2ASigningKey key, CancellationToken token = default);
    }
}
