namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Hosting;

    /// <summary>
    /// Holds a turn back while every Harbor that could run it is at its job limit. The router makes the same choice again
    /// at launch, where a Harbor that is missing altogether is reported to the person.
    /// </summary>
    public sealed class TurnPlacement : ITurnPlacement
    {
        private readonly DatabaseDriver _Database;
        private readonly CaptainLaunchRouter _Router;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="router">Launch router.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public TurnPlacement(DatabaseDriver database, CaptainLaunchRouter router)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Router = router ?? throw new ArgumentNullException(nameof(router));
        }

        /// <inheritdoc />
        public async Task<string?> FindHostWaitAsync(Turn turn, Captain captain, CancellationToken token = default)
        {
            if (turn == null) throw new ArgumentNullException(nameof(turn));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            Conversation? conversation = String.IsNullOrEmpty(turn.ConversationId) ? null : await _Database.Conversations.ReadByIdAsync(turn.ConversationId!).ConfigureAwait(false);
            string? pinned = String.IsNullOrWhiteSpace(conversation?.HarborId) ? null : conversation!.HarborId;
            CaptainLaunchDecision decision = await _Router.DecideAsync(new CaptainLaunchContext(captain, "turn admission")
            {
                TenantId = turn.TenantId,
                UserId = turn.UserId,
                PinnedHarborId = pinned
            }, token).ConfigureAwait(false);
            if (decision.HarborId != null || !decision.CapableHarborsAtCapacity) return null;
            // Without a pin or the requirement, the turn runs on the Admiral host instead of waiting.
            if (!decision.HarborRequired && pinned == null) return null;
            return "Waiting for a Harbor slot: " + decision.Reason;
        }
    }
}
