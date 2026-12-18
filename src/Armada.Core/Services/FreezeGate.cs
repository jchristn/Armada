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
    /// The gate over the stored freezes. It reads them on every question, so a freeze holds across a restart and on every
    /// Admiral that shares the database. Thread-safe.
    /// </summary>
    public sealed class FreezeGate : IFreezeGate
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public FreezeGate(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<FreezeHold?> FindHoldAsync(string tenantId, string? employeeId, string? lineageId, CancellationToken token = default)
        {
            List<Freeze> active = await _Database.Freezes.EnumerateActiveAsync(tenantId ?? "", token).ConfigureAwait(false);
            if (active.Count == 0) return null;
            Lineage? lineage = lineageId != null && active.Any(f => f.Scope == FreezeScopeEnum.Lineage || f.Scope == FreezeScopeEnum.Subtree)
                ? await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false)
                : null;
            HashSet<string>? managers = null;
            Freeze? hold = null;
            foreach (Freeze freeze in active.OrderByDescending(f => f.Cancel))
            {
                bool holds = freeze.Scope == FreezeScopeEnum.Server || freeze.Scope == FreezeScopeEnum.Tenant || (freeze.Scope == FreezeScopeEnum.Employee && freeze.ScopeId == employeeId);
                if (freeze.Scope == FreezeScopeEnum.Lineage && lineage != null)
                    holds = freeze.ScopeId == lineage.Id || await RootOfAsync(freeze.ScopeId, token).ConfigureAwait(false) == lineage.RootLineageId;
                if (freeze.Scope == FreezeScopeEnum.Subtree)
                {
                    managers ??= await ManagersAsync(tenantId ?? "", employeeId, lineage?.RootEmployeeId, token).ConfigureAwait(false);
                    holds = freeze.ScopeId != null && managers.Contains(freeze.ScopeId);
                }
                if (!holds) continue;
                hold = freeze;
                break;
            }

            return hold == null ? null : new FreezeHold { FreezeId = hold.Id, CancelsRunningWork = hold.Cancel, Reason = hold.Reason };
        }

        /// <summary>
        /// Work out what a freeze holds.
        /// </summary>
        /// <param name="freeze">Freeze.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reach.</returns>
        /// <exception cref="ArgumentNullException">freeze is null.</exception>
        public async Task<FreezeReach> ReachAsync(Freeze freeze, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            FreezeReach reach = new FreezeReach { Scope = freeze.Scope, TenantId = freeze.TenantId };
            if (freeze.ScopeId == null) return reach;
            if (freeze.Scope == FreezeScopeEnum.Employee) reach.EmployeeIds.Add(freeze.ScopeId);
            if (freeze.Scope == FreezeScopeEnum.Subtree && freeze.TenantId != null)
            {
                List<Employee> below = await _Database.Employees.EnumerateSubtreeAsync(freeze.TenantId, freeze.ScopeId, token).ConfigureAwait(false);
                reach.EmployeeIds.UnionWith(below.Select(e => e.Id));
                reach.LineageIds.UnionWith(await _Database.Lineages.EnumerateIdsAsync(freeze.TenantId, null, below.Select(e => e.Id).ToList(), token).ConfigureAwait(false));
            }
            if (freeze.Scope == FreezeScopeEnum.Lineage)
            {
                string? root = await RootOfAsync(freeze.ScopeId, token).ConfigureAwait(false);
                if (root != null) reach.LineageIds.UnionWith(await _Database.Lineages.EnumerateIdsAsync(freeze.TenantId, root, null, token).ConfigureAwait(false));
            }
            return reach;
        }

        private async Task<string?> RootOfAsync(string? lineageId, CancellationToken token)
        {
            return lineageId == null ? null : (await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false))?.RootLineageId;
        }

        private async Task<HashSet<string>> ManagersAsync(string tenantId, string? employeeId, string? rootEmployeeId, CancellationToken token)
        {
            HashSet<string> managers = new HashSet<string>(StringComparer.Ordinal);
            foreach (string? id in new[] { employeeId, rootEmployeeId })
                if (id != null && managers.Add(id)) managers.UnionWith((await _Database.Employees.EnumerateChainAsync(tenantId, id, token).ConfigureAwait(false)).Select(e => e.Id));
            return managers;
        }
    }
}
