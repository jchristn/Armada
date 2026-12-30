namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Stored turns. States change through <see cref="Armada.Core.Services.TurnService"/>, which checks the change first.
    /// </summary>
    public interface ITurnMethods
    {
        /// <summary>
        /// Store a turn.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored turn.</returns>
        Task<Turn> CreateAsync(Turn turn, CancellationToken token = default);

        /// <summary>
        /// Read a turn of any tenant.
        /// </summary>
        /// <param name="id">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The turn, or null.</returns>
        Task<Turn?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a turn of one tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The turn, or null.</returns>
        Task<Turn?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read the turns in a state, oldest first.
        /// </summary>
        /// <param name="state">State.</param>
        /// <param name="limit">Most turns to read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The turns.</returns>
        Task<List<Turn>> EnumerateByStateAsync(TurnStateEnum state, int limit, CancellationToken token = default);

        /// <summary>
        /// Count the running turns of every captain that has one.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Counts keyed by captain id.</returns>
        Task<Dictionary<string, int>> CountRunningByCaptainAsync(CancellationToken token = default);

        /// <summary>
        /// Admit a queued turn: take a slot of its captain and set the turn Running, in one transaction that holds the
        /// captain's row (and its login's, when the login caps concurrency), the way a mission is claimed. A turn that a wake
        /// started is admitted only while fewer than <paramref name="maxWakes"/> wakes of its tenant are at work.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="captainId">Captain id.</param>
        /// <param name="ceiling">Server ceiling on a captain's concurrency.</param>
        /// <param name="maxWakes">The most wakes of one tenant at work at once.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the turn is now Running; false when the captain, its login or the wakes have no room, the turn is no longer queued, or it now waits for another captain.</returns>
        Task<bool> TryClaimAsync(string turnId, string captainId, int ceiling, int maxWakes, CancellationToken token = default);

        /// <summary>
        /// Move a queued turn to another captain, forget why it waited, and give its conversation the same captain, in one
        /// transaction.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="captainId">Captain id, or null for any the routing allows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the turn moved; false when it is no longer queued, and then nothing changed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turnId is null or empty.</exception>
        Task<bool> TryReassignAsync(string turnId, string? captainId, CancellationToken token = default);

        /// <summary>
        /// Whether a queued turn was started by a wake whose tenant has that many wakes at work already. To say why a turn
        /// waits; <see cref="TryClaimAsync"/> checks it again as it starts the turn.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="maxWakes">The most wakes of one tenant at work at once.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it has to wait.</returns>
        Task<bool> IsOverWakeLimitAsync(string turnId, int maxWakes, CancellationToken token = default);

        /// <summary>
        /// Move a turn from one state to another, if it is still in the first.
        /// </summary>
        /// <param name="id">Turn id.</param>
        /// <param name="from">State it must be in.</param>
        /// <param name="to">New state.</param>
        /// <param name="reason">Why it ended, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the turn moved.</returns>
        /// <exception cref="System.InvalidOperationException">Thrown when <see cref="Armada.Core.Services.TurnStateMachine"/> does not allow the change.</exception>
        Task<bool> TryTransitionAsync(string id, TurnStateEnum from, TurnStateEnum to, string? reason, CancellationToken token = default);

        /// <summary>
        /// Record why a queued turn waits.
        /// </summary>
        /// <param name="id">Turn id.</param>
        /// <param name="reason">Typed reason.</param>
        /// <param name="detail">The wait in one sentence.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetWaitAsync(string id, MissionAssignmentBlockerReasonEnum reason, string? detail, CancellationToken token = default);

        /// <summary>
        /// Record the run token of a turn.
        /// </summary>
        /// <param name="id">Turn id.</param>
        /// <param name="runTokenId">Run token id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetRunTokenAsync(string id, string runTokenId, CancellationToken token = default);

        /// <summary>
        /// Record the message reserved for the reply.
        /// </summary>
        /// <param name="id">Turn id.</param>
        /// <param name="messageId">Message id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetReplyMessageAsync(string id, string messageId, CancellationToken token = default);

        /// <summary>
        /// Record the person a turn acts for.
        /// </summary>
        /// <param name="id">Turn id.</param>
        /// <param name="userId">User id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetUserAsync(string id, string userId, CancellationToken token = default);

        /// <summary>
        /// Read the interrupted turns of an employee that had started and that no later turn was told about, oldest first.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id, or null for turns without one.</param>
        /// <param name="conversationId">Conversation of the turn that is about to run, or null outside a conversation.</param>
        /// <param name="limit">Most turns to read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The turns.</returns>
        Task<List<Turn>> EnumerateUntoldInterruptedAsync(string tenantId, string? employeeId, string? conversationId, int limit, CancellationToken token = default);

        /// <summary>
        /// Record which turn was told about an interrupted one.
        /// </summary>
        /// <param name="id">Interrupted turn.</param>
        /// <param name="toldByTurnId">Turn that was told.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task MarkToldAsync(string id, string toldByTurnId, CancellationToken token = default);

        /// <summary>
        /// Delete the turns that ended before a time, and the speakers recorded before it whose turn is gone.
        /// </summary>
        /// <param name="beforeUtc">Time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of turns deleted.</returns>
        Task<int> DeleteEndedAsync(DateTime beforeUtc, CancellationToken token = default);

        /// <summary>
        /// The newest turn of a conversation that belongs to a lineage, or null.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The turn, or null.</returns>
        Task<Turn?> ReadLatestWithLineageAsync(string tenantId, string conversationId, CancellationToken token = default);

        /// <summary>
        /// The turn of a conversation that was under way at a moment: the newest that had started by then.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="atUtc">The moment, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The turn, or null.</returns>
        Task<Turn?> ReadStartedByAsync(string tenantId, string conversationId, DateTime atUtc, CancellationToken token = default);

        /// <summary>
        /// The first turn of a conversation that started at a moment or later.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="sinceUtc">The moment, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The turn, or null.</returns>
        Task<Turn?> ReadFirstStartedSinceAsync(string tenantId, string conversationId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// Count the turns made since a moment in lineages whose root is one employee. Summaries and narrations are the
        /// Admiral's own housekeeping and are not counted.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null.</param>
        /// <param name="rootEmployeeId">Root employee id.</param>
        /// <param name="sinceUtc">Counted from here.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountForRootAsync(string? tenantId, string rootEmployeeId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// The lineages, of those given, that have a turn queued or running.
        /// </summary>
        /// <param name="lineageIds">Lineage ids.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Lineage ids.</returns>
        Task<List<string>> FindOpenLineagesAsync(List<string> lineageIds, CancellationToken token = default);
    }
}
