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

    /// <summary>
    /// Cancels what still waits under the root of a lineage that a guard froze, and closes every lineage under it. What runs was
    /// stopped before.
    /// </summary>
    internal sealed class LineageCloser
    {
        private readonly DatabaseDriver _Database;
        private readonly LineageContext _Lineages;
        private readonly MissionTransitions _Transitions;

        internal LineageCloser(DatabaseDriver database, LineageContext lineages, MissionTransitions transitions)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
            _Transitions = transitions ?? throw new ArgumentNullException(nameof(transitions));
        }

        // Call it while the freeze still holds, so that nothing it cancels can start.
        internal async Task<List<Lineage>> CancelWaitingAsync(Freeze freeze, CancellationToken token)
        {
            Lineage? root = await _Database.Lineages.ReadAsync(freeze.ScopeId!, token).ConfigureAwait(false);
            List<Lineage> open = new List<Lineage>();
            if (root == null) return open;
            foreach (string id in await _Database.Lineages.EnumerateIdsAsync(root.TenantId, root.RootLineageId, null, token).ConfigureAwait(false))
            {
                foreach (string missionId in await _Database.Lineages.EnumerateUnfinishedMissionsAsync(id, token).ConfigureAwait(false)) await CancelAsync(missionId, freeze, token).ConfigureAwait(false);
                await _Database.Lineages.CancelVoyagesAsync(id, DateTime.UtcNow, token).ConfigureAwait(false);
                Lineage? lineage = await _Database.Lineages.ReadAsync(id, token).ConfigureAwait(false);
                if (lineage != null) open.Add(lineage);
            }

            return open;
        }

        internal async Task CloseAsync(List<Lineage> open, string? userId, CancellationToken token)
        {
            // A lineage closes after those it opened.
            foreach (Lineage lineage in open.OrderByDescending(l => l.CreatedUtc).ThenByDescending(l => l.Id, StringComparer.Ordinal))
            {
                Lineage? now = await _Database.Lineages.ReadAsync(lineage.Id, token).ConfigureAwait(false);
                if (now != null) await _Lineages.CloseAsync(now, userId, token).ConfigureAwait(false);
            }
        }

        // What a waiting mission produced stays on its branch.
        private async Task CancelAsync(string missionId, Freeze freeze, CancellationToken token)
        {
            Mission? mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (mission == null || MissionStateMachine.IsTerminal(mission.Status)) return;
            MissionStatusEnum before = mission.Status;
            mission.CompletedUtc = DateTime.UtcNow;
            mission.FailureKind = MissionFailureKindEnum.OperatorAction;
            mission.FailureReason = "Cancelled when a person closed its lineage to settle freeze " + freeze.Id + ".";
            await _Transitions.TryTransitionAsync(mission, new[] { before }, MissionStatusEnum.Cancelled, null, token).ConfigureAwait(false);
        }
    }
}
