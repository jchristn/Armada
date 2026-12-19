namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads the acts that led to a trip: the lineages from the root down to the one that tripped, then its newest missions and
    /// turns.
    /// </summary>
    internal static class GuardChain
    {
        internal const int MaxActs = 25;
        private const int _MaxLineages = 10;

        internal static async Task<List<GuardAct>> ReadAsync(DatabaseDriver database, Lineage lineage, CancellationToken token)
        {
            List<GuardAct> opened = new List<GuardAct>();
            Lineage? at = lineage;
            while (at != null && opened.Count < _MaxLineages)
            {
                opened.Add(new GuardAct
                {
                    Kind = GuardActKindEnum.Lineage, Id = at.Id, Title = at.RootKind + (at.RootReference == null ? "" : " " + at.RootReference), EmployeeId = at.RootEmployeeId, Hop = at.OriginHop, CreatedUtc = at.CreatedUtc
                });
                at = at.CausedByLineageId == null ? null : await database.Lineages.ReadAsync(at.CausedByLineageId, token).ConfigureAwait(false);
            }

            opened.Reverse();
            opened.AddRange(await database.GuardEvents.ReadActsAsync(lineage.Id, MaxActs - opened.Count, token).ConfigureAwait(false));
            return opened;
        }
    }
}
