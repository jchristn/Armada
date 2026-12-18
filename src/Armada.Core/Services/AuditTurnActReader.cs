namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Reads a turn's acts from the agent audit, and from the proposals of its conversation for the acts a person approved:
    /// those ran as the person and not with the token of the turn.
    /// </summary>
    public sealed class AuditTurnActReader : ITurnActReader
    {
        private readonly AgentAuditService _Audit;
        private readonly ITurnActReader _Proposals;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="audit">Agent audit.</param>
        /// <param name="proposals">Reader of the conversation's proposals.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AuditTurnActReader(AgentAuditService audit, ITurnActReader proposals)
        {
            _Audit = audit ?? throw new ArgumentNullException(nameof(audit));
            _Proposals = proposals ?? throw new ArgumentNullException(nameof(proposals));
        }

        /// <inheritdoc />
        public async Task<List<TurnAct>> ReadAsync(Turn turn, int limit, CancellationToken token = default)
        {
            if (turn == null) throw new ArgumentNullException(nameof(turn));
            List<TurnAct> acts = await _Proposals.ReadAsync(turn, limit, token).ConfigureAwait(false);
            acts.AddRange((await _Audit.ReadMadeByRunAsync(turn.Id, null, token).ConfigureAwait(false)).Where(a => a.ProposalId == null).Select(a => new TurnAct
            {
                Name = a.Tool,
                Summary = a.Summary ?? a.SubjectId ?? String.Empty,
                Outcome = a.Result.ToString(),
                AtUtc = a.CreatedUtc
            }));
            return acts.OrderBy(a => a.AtUtc).Take(Math.Max(1, limit)).ToList();
        }
    }
}
