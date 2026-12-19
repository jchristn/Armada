namespace Armada.Server.A2A
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The seam through which peers (AG-4.12) reach the A2A binding: a peer's credential, which employees it may see, whether
    /// it may send a task now (AG-4.20), where its task goes in the lineages, and the record that a task came from it.
    /// <see cref="PeerA2AAuthenticator"/> implements it on the peer service.
    /// </summary>
    public interface IA2APeerAuthenticator
    {
        /// <summary>
        /// The peer a credential belongs to.
        /// </summary>
        /// <param name="tenantId">The tenant in the request's address.</param>
        /// <param name="authorization">The Authorization header, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The peer's caller, with its principal, or null when the credential is not a peer's of that tenant.</returns>
        Task<A2ACaller?> AuthenticateAsync(string tenantId, string? authorization, CancellationToken token = default);

        /// <summary>
        /// Whether a peer may see an employee at all: its card, its tasks.
        /// </summary>
        /// <param name="peer">The peer.</param>
        /// <param name="employee">The employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the employee is in the peer's scope.</returns>
        Task<bool> MayAskAsync(A2ACaller peer, Employee employee, CancellationToken token = default);

        /// <summary>
        /// Whether a peer may send an employee a new task now: in scope and inside its rates and the tenant's.
        /// </summary>
        /// <param name="peer">The peer.</param>
        /// <param name="employee">The employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The admission.</returns>
        Task<PeerAdmission> AdmitAsync(A2ACaller peer, Employee employee, CancellationToken token = default);

        /// <summary>
        /// Where a peer's new task goes in the lineages.
        /// </summary>
        /// <param name="peer">The peer.</param>
        /// <param name="employee">The employee.</param>
        /// <param name="declaredHop">The hop the peer declared, or null.</param>
        /// <param name="contextId">The context it sent, or null.</param>
        /// <param name="referenceTaskIds">The tasks it named, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lineage, hop and depth.</returns>
        Task<LineagePosition> PlaceAsync(A2ACaller peer, Employee employee, int? declaredHop, string? contextId, IReadOnlyList<string>? referenceTaskIds, CancellationToken token = default);

        /// <summary>
        /// Record that a stored task came from a peer.
        /// </summary>
        /// <param name="peer">The peer.</param>
        /// <param name="task">The task.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task TaskCreatedAsync(A2ACaller peer, AgentTask task, CancellationToken token = default);
    }
}
