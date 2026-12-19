namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Remembers that a run read a report written for an owner through ReadAcross (AG-11.1). Such a report is for that person
    /// alone, so for the rest of its turn or mission the run writes no note and files reports for the owner only.
    /// </summary>
    internal static class OwnerReportReads
    {
        /// <summary>
        /// Event type and entity type of such a read. The entity is the turn, or the mission of a run that has no turn.
        /// </summary>
        internal const string EventType = "report.owner_read_across";

        /// <summary>
        /// Record the read, once per turn or mission. A read that cannot be recorded throws, so the report is not handed out.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="caller">The run.</param>
        /// <param name="report">The report.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal static async Task RecordAsync(DatabaseDriver database, AuthContext caller, Report report, CancellationToken token)
        {
            string? run = RunOf(caller.TurnId, caller.MissionId);
            if (run == null || await HasAsync(database, report.TenantId, caller.TurnId, caller.MissionId, token).ConfigureAwait(false)) return;
            await database.Events.CreateAsync(new ArmadaEvent(EventType, "Read report " + report.Id + ", which was written for an owner.")
            {
                TenantId = report.TenantId,
                EntityType = EventType,
                EntityId = run,
                EmployeeId = caller.EmployeeId,
                MissionId = caller.MissionId,
                LineageId = caller.LineageId
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether a turn or mission read such a report.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="turnId">Turn, or null.</param>
        /// <param name="missionId">Mission, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it did.</returns>
        internal static async Task<bool> HasAsync(DatabaseDriver database, string? tenantId, string? turnId, string? missionId, CancellationToken token)
        {
            string? run = RunOf(turnId, missionId);
            if (run == null) return false;
            return (await database.Events.EnumerateByEntityAsync(tenantId ?? Constants.DefaultTenantId, EventType, run, 1, token).ConfigureAwait(false)).Count > 0;
        }

        private static string? RunOf(string? turnId, string? missionId)
        {
            return !String.IsNullOrEmpty(turnId) ? turnId : String.IsNullOrEmpty(missionId) ? null : missionId;
        }
    }
}
