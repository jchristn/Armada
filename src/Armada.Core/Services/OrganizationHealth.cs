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
    /// The health of employees on the org chart and on a desk (AG-5.10): the latest report, when it is at most a week old,
    /// together with what Armada measured. The worst of them is the health, and each one that counts is a reason.
    /// </summary>
    public sealed class OrganizationHealth
    {
        #region Public-Members

        /// <summary>
        /// How long a report's health counts.
        /// </summary>
        public static readonly TimeSpan ReportFreshness = TimeSpan.FromDays(7);

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public OrganizationHealth(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Set the health, its reasons and the next wake on every node of some trees.
        /// </summary>
        /// <param name="trees">Trees.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when trees is null.</exception>
        public async Task StampAsync(IReadOnlyList<OrganizationTreeNode> trees, DateTime nowUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trees);
            foreach (IGrouping<string, OrganizationTreeNode> tenant in trees.GroupBy(t => t.Employee.TenantId ?? Constants.DefaultTenantId, StringComparer.Ordinal))
            {
                Dictionary<string, EmployeeSignals> signals = await _Database.Desks.ReadSignalsAsync(tenant.Key, nowUtc - ReportFreshness, token).ConfigureAwait(false);
                List<Freeze> freezes = await _Database.Freezes.EnumerateActiveAsync(tenant.Key, token).ConfigureAwait(false);
                Dictionary<string, NextWake> wakes = (await _Database.Wakes.EnumerateNextAsync(tenant.Key, null, token).ConfigureAwait(false)).ToDictionary(w => w.EmployeeId, StringComparer.Ordinal);
                foreach (OrganizationTreeNode tree in tenant) Stamp(tree, signals, freezes, wakes, freezes.Any(IsEverything));
            }
        }

        #endregion

        #region Private-Methods

        private static bool IsEverything(Freeze freeze)
        {
            return freeze.Scope == FreezeScopeEnum.Tenant || freeze.Scope == FreezeScopeEnum.Server;
        }

        // Returns how many employees of the tree, its top included, report Unhealthy.
        private static int Stamp(OrganizationTreeNode node, Dictionary<string, EmployeeSignals> signals, List<Freeze> freezes, Dictionary<string, NextWake> wakes, bool frozenFromAbove)
        {
            string id = node.Employee.Id;
            bool held = frozenFromAbove || freezes.Any(f => f.Scope == FreezeScopeEnum.Subtree && String.Equals(f.ScopeId, id, StringComparison.Ordinal));
            int below = 0;
            foreach (OrganizationTreeNode report in node.Reports) below += Stamp(report, signals, freezes, wakes, held);
            bool frozen = held || node.Employee.Status == EmployeeStatusEnum.Frozen || freezes.Any(f => f.Scope == FreezeScopeEnum.Employee && String.Equals(f.ScopeId, id, StringComparison.Ordinal));
            node.NextWake = wakes.TryGetValue(id, out NextWake? next) ? next : new NextWake { EmployeeId = id };
            node.NextWake.Frozen = frozen;
            signals.TryGetValue(id, out EmployeeSignals? own);

            ReportHealthEnum health = ReportHealthEnum.Healthy;
            List<string> reasons = new List<string>();
            if (own != null && own.ReportHealth != ReportHealthEnum.Unknown)
            {
                health = own.ReportHealth;
                reasons.Add("Its latest report (" + own.ReportId + ") says " + own.ReportHealth + ".");
            }

            if (own != null && own.Escalations > 0)
            {
                health = Worst(health, ReportHealthEnum.AtRisk);
                reasons.Add(own.Escalations + (own.Escalations == 1 ? " escalation waits for it." : " escalations wait for it."));
            }

            if (frozen)
            {
                health = Worst(health, ReportHealthEnum.AtRisk);
                reasons.Add("A freeze holds it.");
            }
            else if (node.Reports.Any(r => freezes.Any(f => String.Equals(f.ScopeId, r.Employee.Id, StringComparison.Ordinal))))
            {
                health = Worst(health, ReportHealthEnum.AtRisk);
                reasons.Add("A freeze holds one of its direct reports.");
            }

            if (below > 0)
            {
                health = Worst(health, ReportHealthEnum.AtRisk);
                reasons.Add(below + (below == 1 ? " employee below it reports Unhealthy." : " employees below it report Unhealthy."));
            }

            if (own?.LastWake == WakeOutcomeEnum.Failed || own?.LastWake == WakeOutcomeEnum.Attention)
            {
                health = Worst(health, own.LastWake == WakeOutcomeEnum.Failed ? ReportHealthEnum.Unhealthy : ReportHealthEnum.AtRisk);
                reasons.Add("Its last wake ended " + own.LastWake + ".");
            }

            node.Health = health;
            node.HealthReasons = reasons;
            return below + (own?.ReportHealth == ReportHealthEnum.Unhealthy ? 1 : 0);
        }

        private static ReportHealthEnum Worst(ReportHealthEnum a, ReportHealthEnum b)
        {
            return Rank(a) >= Rank(b) ? a : b;
        }

        private static int Rank(ReportHealthEnum health)
        {
            return health == ReportHealthEnum.Unhealthy ? 3 : health == ReportHealthEnum.AtRisk ? 2 : health == ReportHealthEnum.Healthy ? 1 : 0;
        }

        #endregion
    }
}
