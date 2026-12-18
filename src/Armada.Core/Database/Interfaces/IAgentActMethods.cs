namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the agent audit. Rows are added and completed, and never changed otherwise.
    /// </summary>
    public interface IAgentActMethods
    {
        /// <summary>Add acts, in one transaction.</summary>
        Task CreateAsync(IReadOnlyList<AgentAct> acts, CancellationToken token = default);

        /// <summary>Store how an act ended: the decision, the result and what came of it. Only a row that is Started changes.</summary>
        Task<bool> CompleteAsync(AgentAct act, CancellationToken token = default);

        /// <summary>Read one act.</summary>
        Task<AgentAct?> ReadAsync(string id, AgentActScopeFilter scope, CancellationToken token = default);

        /// <summary>Read one page.</summary>
        Task<EnumerationResult<AgentAct>> EnumerateAsync(AgentActQuery query, AgentActScopeFilter scope, CancellationToken token = default);

        /// <summary>The acts of one run that were not reads and were begun, oldest first. Give a turn, or a mission.</summary>
        Task<List<AgentAct>> EnumerateMadeByRunAsync(string? turnId, string? missionId, int limit, CancellationToken token = default);

        /// <summary>For each authority item named, when an act of the employee last went ahead on it. Items never used are left out.</summary>
        Task<Dictionary<string, DateTime>> ReadLastUsesAsync(string tenantId, string employeeId, IReadOnlyCollection<string> itemIds, CancellationToken token = default);

        /// <summary>Delete acts older than a time, at most <paramref name="limit"/> of them. Returns the number deleted.</summary>
        Task<int> DeleteBeforeAsync(DateTime cutoffUtc, int limit, CancellationToken token = default);
    }
}
