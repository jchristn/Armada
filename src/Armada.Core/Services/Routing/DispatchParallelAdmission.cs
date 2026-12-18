namespace Armada.Core.Services.Routing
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
    /// The dispatcher's side of a Dispatch item's parallel limit (AG-6.12). Dispatch refuses new work at the limit
    /// (<see cref="Armada.Core.Services.Authority.AuthorityService"/>); work that was let through anyway (approved by a person,
    /// restarted, added to a voyage) waits here until one of the employee's voyages or missions finishes, with the reason
    /// <see cref="MissionAssignmentBlockerReasonEnum.DispatchParallelLimit"/> naming what runs ahead of it. A voyage counts once.
    /// </summary>
    internal sealed class DispatchParallelAdmission
    {
        private readonly DatabaseDriver _Database;

        internal DispatchParallelAdmission(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        internal async Task<MissionAssignmentBlocker?> EvaluateAsync(Mission mission, CancellationToken token)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (String.IsNullOrEmpty(mission.RequestedByEmployeeId) || String.IsNullOrEmpty(mission.TenantId)) return null;
            int? limit = await LimitAsync(mission.TenantId, mission.RequestedByEmployeeId, token).ConfigureAwait(false);
            if (!limit.HasValue) return null;

            List<DispatchRunningMission> started = (await _Database.DispatchTerms.EnumerateStartedAsync(mission.TenantId, mission.RequestedByEmployeeId, token).ConfigureAwait(false))
                .Where(m => m.MissionId != mission.Id).ToList();
            string own = UnitOf(mission.Id, mission.VoyageId);
            List<string> units = started.Select(m => UnitOf(m.MissionId, m.VoyageId)).Distinct(StringComparer.Ordinal).ToList();
            if (units.Contains(own) || units.Count < limit.Value) return null;

            Employee? employee = await _Database.Employees.ReadAsync(mission.TenantId, mission.RequestedByEmployeeId, token).ConfigureAwait(false);
            string who = employee?.Name ?? mission.RequestedByEmployeeId;
            MissionAssignmentBlocker blocker = new MissionAssignmentBlocker
            {
                Reason = MissionAssignmentBlockerReasonEnum.DispatchParallelLimit,
                Summary = who + " already runs " + units.Count + " voyages or missions outside a voyage, the most its Dispatch authority allows at once ("
                    + limit.Value + "). This mission starts when one of them finishes."
            };
            blocker.SetBlockingMissions(started.Select(m => m.MissionId));
            return blocker;
        }

        // The limit of the employee's Dispatch items: none when one of them has no limit, else the largest.
        private async Task<int?> LimitAsync(string tenantId, string employeeId, CancellationToken token)
        {
            DateTime now = DateTime.UtcNow;
            List<AuthorityItem> items = (await _Database.AuthorityItems.EnumerateHeldAsync(tenantId, employeeId, token).ConfigureAwait(false))
                .Where(i => i.Kind == AuthorityKindEnum.Dispatch && !i.RevokedUtc.HasValue && (!i.ExpiresUtc.HasValue || i.ExpiresUtc.Value > now)).ToList();
            if (items.Count == 0 || items.Any(i => !i.ParallelLimit.HasValue)) return null;
            return items.Max(i => i.ParallelLimit!.Value);
        }

        private static string UnitOf(string missionId, string? voyageId)
        {
            return String.IsNullOrEmpty(voyageId) ? "msn:" + missionId : "vyg:" + voyageId;
        }
    }
}
