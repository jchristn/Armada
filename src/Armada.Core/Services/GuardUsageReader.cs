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
    /// Fills in how much of each guard limit is used: what a lineage has counted under its root, and what an organization and an
    /// employee count now. A guard that counts one act or one minute has no standing count and stays null.
    /// </summary>
    internal sealed class GuardUsageReader
    {
        private readonly DatabaseDriver _Database;
        private readonly LoopGuard _Guard;

        internal GuardUsageReader(DatabaseDriver database, LoopGuard guard)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Guard = guard ?? throw new ArgumentNullException(nameof(guard));
        }

        internal async Task FillAsync(List<GuardLimitInForce> limits, string tenantId, string? employeeId, Lineage? lineage, CancellationToken token)
        {
            if (lineage != null) await FillLineageAsync(limits, lineage, token).ConfigureAwait(false);
            if (employeeId != null) await FillEmployeeAsync(limits, tenantId, employeeId, token).ConfigureAwait(false);
        }

        private async Task FillLineageAsync(List<GuardLimitInForce> limits, Lineage lineage, CancellationToken token)
        {
            Lineage root = lineage.Id == lineage.RootLineageId ? lineage : await _Database.Lineages.ReadAsync(lineage.RootLineageId, token).ConfigureAwait(false) ?? lineage;
            LineageTotals totals = await _Database.Lineages.ReadTotalsAsync(root.Id, token).ConfigureAwait(false);
            Set(limits, "lineageWork", totals.Work);
            Set(limits, "hopLimit", totals.HighestHop);
            Set(limits, LoopGuard.SettingFor(GuardEnum.LineageAge, root), Math.Max(0, (long)(_Guard.Now - root.CreatedUtc).TotalDays));
            // A release allows as much again, so the limit that stops it is the sum.
            foreach (GuardEnum guard in new[] { GuardEnum.LineageWork, GuardEnum.LineageAge })
            {
                GuardLimitInForce limit = Find(limits, LoopGuard.SettingFor(guard, root));
                limit.Limit = await _Guard.AllowedAsync(guard, root.Id, limit, DateTime.MinValue, token).ConfigureAwait(false);
            }
        }

        private async Task FillEmployeeAsync(List<GuardLimitInForce> limits, string tenantId, string employeeId, CancellationToken token)
        {
            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(tenantId, employeeId, token).ConfigureAwait(false);
            Employee? root = chain.FirstOrDefault(e => e.ParentEmployeeId == null);
            if (root == null) return;
            DateTime today = _Guard.Now.Date;
            List<Employee> organization = (await _Database.Employees.EnumerateSubtreeAsync(tenantId, root.Id, token).ConfigureAwait(false)).Where(e => e.Status != EmployeeStatusEnum.Retired).ToList();
            Set(limits, "treeDepth", chain.Count - 1);
            Set(limits, "span", organization.Count(e => e.ParentEmployeeId == employeeId));
            Set(limits, "headcount", organization.Count);
            Set(limits, "hireRate", await _Database.EmployeeTemplates.CountHiresSinceAsync(tenantId, employeeId, today, token).ConfigureAwait(false));
            Set(limits, "rootsOpened", await _Database.Lineages.CountOpenedAsync(tenantId, root.Id, today, token).ConfigureAwait(false));
            Set(limits, "runsPerDay", await _Database.Lineages.CountMissionsAsync(tenantId, root.Id, today, token).ConfigureAwait(false) + await _Guard.Turns.CountAsync(tenantId, root.Id, today, token).ConfigureAwait(false));
            GuardLimitInForce runs = Find(limits, "runsPerDay");
            runs.Limit = await _Guard.AllowedAsync(GuardEnum.RunsPerDay, root.Id, runs, today, token).ConfigureAwait(false);
        }

        private static GuardLimitInForce Find(List<GuardLimitInForce> limits, string setting)
        {
            return limits.Single(l => l.Setting == setting);
        }

        private static void Set(List<GuardLimitInForce> limits, string setting, long used)
        {
            Find(limits, setting).Used = used;
        }
    }
}
