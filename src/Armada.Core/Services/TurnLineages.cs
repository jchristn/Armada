namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// What the lineage rules need to know about turns, read from the stored turns.
    /// </summary>
    public sealed class TurnLineages : ILineageTurns
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public TurnLineages(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<LineagePosition?> FindPositionAsync(string turnId, CancellationToken token = default)
        {
            Turn? turn = await _Database.Turns.ReadAsync(turnId, token).ConfigureAwait(false);
            if (turn?.LineageId == null) return null;
            // A turn that took up a message, a late answer or an assignment stands where that stood, so a chain of them never starts over.
            int taken = await _Database.AgentMessages.ReadHighestHopAsync(turnId, token).ConfigureAwait(false);
            List<string> held = (await _Database.EmployeeInbox.EnumerateByTurnAsync(turnId, token).ConfigureAwait(false)).Select(i => i.Id).ToList();
            foreach (AgentTask task in held.Count == 0 ? new List<AgentTask>() : await _Database.AgentTasks.EnumerateByInboxItemsAsync(held, token).ConfigureAwait(false))
                if (String.Equals(task.LineageId, turn.LineageId, StringComparison.Ordinal)) taken = Math.Max(taken, task.Hop);
            return new LineagePosition { LineageId = turn.LineageId, Hop = Math.Max(turn.Hop, taken), Depth = turn.Depth };
        }

        /// <inheritdoc />
        public Task<long> CountAsync(string? tenantId, string rootEmployeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            return _Database.Turns.CountForRootAsync(tenantId, rootEmployeeId, sinceUtc, token);
        }

        /// <inheritdoc />
        public async Task<HashSet<string>> FindOpenAsync(List<string> lineageIds, CancellationToken token = default)
        {
            return (await _Database.Turns.FindOpenLineagesAsync(lineageIds, token).ConfigureAwait(false)).ToHashSet(StringComparer.Ordinal);
        }
    }
}
