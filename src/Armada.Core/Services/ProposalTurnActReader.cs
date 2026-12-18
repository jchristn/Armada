namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Reads a turn's acts from the proposals of its conversation. Everything a conversation turn changes goes through a proposal
    /// (approved by the person or at once by the conversation's policy), so the proposals made while the turn ran are its acts.
    /// </summary>
    public sealed class ProposalTurnActReader : ITurnActReader
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public ProposalTurnActReader(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<List<TurnAct>> ReadAsync(Turn turn, int limit, CancellationToken token = default)
        {
            if (turn == null) throw new ArgumentNullException(nameof(turn));
            if (String.IsNullOrEmpty(turn.ConversationId) || !turn.StartedUtc.HasValue) return new List<TurnAct>();
            List<Proposal> proposals = await _Database.Proposals.EnumerateByConversationAsync(turn.TenantId, turn.ConversationId!, null, token).ConfigureAwait(false);
            DateTime from = turn.StartedUtc.Value.AddSeconds(-1);
            DateTime to = turn.EndedUtc ?? DateTime.MaxValue;
            return proposals.Where(p => p.Source == ProposalSourceEnum.Captain && p.CreatedUtc >= from && p.CreatedUtc <= to)
                .OrderBy(p => p.CreatedUtc)
                .Take(Math.Max(1, limit))
                .Select(p => new TurnAct
                {
                    Name = p.ToolName,
                    Summary = p.SummaryText,
                    Outcome = p.Status.ToString(),
                    AtUtc = p.CreatedUtc
                }).ToList();
        }
    }
}
