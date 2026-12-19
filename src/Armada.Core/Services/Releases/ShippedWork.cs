namespace Armada.Core.Services.Releases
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
    /// Finds the traces of the work a new release ships (AG-9.7), so that one trace leads from the message that asked for a change
    /// to the package that holds it.
    /// </summary>
    internal static class ShippedWork
    {
        private const int _MaxMissions = 100;

        /// <summary>
        /// The trace contexts of the lineages whose missions landed on a vessel since its last shipped release. The work of other
        /// releases and of standing orders is left out: the one ships, and the others go on.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trace contexts, none when nothing collected traces.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        internal static async Task<List<string>> TracesAsync(DatabaseDriver database, string tenantId, string vesselId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(database);
            List<string> traces = new List<string>();
            if (!LineageTrace.IsListening) return traces;
            List<Release> shipped = await database.Releases.EnumerateAllAsync(new ReleaseQuery { TenantId = tenantId, VesselId = vesselId, Status = ReleaseStatusEnum.Shipped }, token).ConfigureAwait(false);
            DateTime since = shipped.Select(r => r.PublishedUtc ?? r.CreatedUtc).DefaultIfEmpty(DateTime.MinValue).Max();
            EnumerationResult<Mission> landed = await database.Missions.EnumerateAsync(tenantId, new EnumerationQuery { VesselId = vesselId, Status = MissionStatusEnum.Complete.ToString(), MaxResults = _MaxMissions }, token).ConfigureAwait(false);
            foreach (string id in landed.Objects.Where(m => m.CompletedUtc > since).Select(m => m.LineageId).OfType<string>().Distinct(StringComparer.Ordinal))
            {
                Lineage? lineage = await database.Lineages.ReadAsync(id, token).ConfigureAwait(false);
                if (lineage?.TraceParent == null || lineage.RootKind == LineageRootKindEnum.Release || lineage.RootKind == LineageRootKindEnum.Schedule || lineage.RootKind == LineageRootKindEnum.Trigger) continue;
                traces.Add(lineage.TraceParent);
            }

            return traces;
        }
    }
}
