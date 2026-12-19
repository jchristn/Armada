namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The rows of one day of one tenant while they are added up.
    /// </summary>
    internal sealed class DayRollup
    {
        internal const string Work = "Work";

        internal const string Coordination = "Coordination";

        private readonly OrganizationTree _Tree;
        private readonly Dictionary<string, string> _Chains;
        private readonly Dictionary<string, RollupRow> _Rows = new Dictionary<string, RollupRow>(StringComparer.Ordinal);

        // The chains already stored for the day win over the tree as it stands now.
        internal DayRollup(OrganizationTree tree, Dictionary<string, string> chains)
        {
            _Tree = tree;
            _Chains = chains;
            foreach (OrganizationPlace place in tree.Places.Where(p => !p.Retired))
                Add(new RollupRow { EmployeeId = place.Id, Measure = InsightMeasures.Present, Breakdown = tree.KindOf(place), Amount = 1 });
        }

        internal void Add(IEnumerable<RollupRow> rows)
        {
            foreach (RollupRow row in rows) Add(row);
        }

        internal void AddUsage(InsightUsageRow usage, decimal? cost)
        {
            if (usage.Usage.TotalTokens != 0) Add(Copy(usage.Key, InsightMeasures.Tokens, usage.Coordination ? Coordination : Work, usage.Usage.TotalTokens, usage.Key.Estimated));
            if (cost.HasValue)
            {
                long micros = (long)Math.Round(cost.Value * 1000000m);
                if (micros != 0) Add(Copy(usage.Key, InsightMeasures.CostMicros, usage.Coordination ? Coordination : Work, micros, usage.Usage.ReportedCost == null));
            }
            else if (usage.Usage.TotalTokens != 0)
            {
                Add(Copy(usage.Key, InsightMeasures.TokensUnpriced, usage.Usage.Model, usage.Usage.TotalTokens, usage.Key.Estimated));
            }
        }

        internal List<RollupRow> Employees()
        {
            return _Rows.Values.Where(r => r.Amount != 0).OrderBy(r => r.Key, StringComparer.Ordinal).ToList();
        }

        // Sums of the rows of employees, and the mark that says the day was rolled up.
        internal List<RollupRow> Organizations()
        {
            Dictionary<string, RollupRow> sums = new Dictionary<string, RollupRow>(StringComparer.Ordinal);
            foreach (RollupRow row in Employees())
            {
                RollupRow key = new RollupRow { ExecutiveId = row.ExecutiveId, Measure = row.Measure, Breakdown = row.Breakdown, Estimated = row.Estimated };
                if (!sums.TryGetValue(key.Key, out RollupRow? sum)) sums[key.Key] = sum = key;
                sum.Amount += row.Amount;
            }

            List<RollupRow> rows = sums.Values.OrderBy(r => r.Key, StringComparer.Ordinal).ToList();
            rows.Add(new RollupRow { Measure = InsightMeasures.DayRolled, Amount = 1 });
            return rows;
        }

        private void Add(RollupRow row)
        {
            Place(row);
            if (_Rows.TryGetValue(row.Key, out RollupRow? known)) known.Amount += row.Amount;
            else _Rows[row.Key] = row;
        }

        private void Place(RollupRow row)
        {
            if (row.ExecutiveId == InsightScopes.Unattributed)
            {
                row.EmployeeId = InsightScopes.Unattributed;
                return;
            }

            if (row.EmployeeId.Length == 0) row.EmployeeId = row.ExecutiveId;
            if (row.EmployeeId.Length == 0)
            {
                row.ExecutiveId = InsightScopes.Direct;
                row.EmployeeId = InsightScopes.Direct;
                return;
            }

            if (!_Chains.TryGetValue(row.EmployeeId, out string? chain))
            {
                List<string> ids = _Tree.ChainOf(row.EmployeeId);
                if (ids.Count == 0) ids = row.ExecutiveId.Length == 0 || row.ExecutiveId == row.EmployeeId ? new List<string> { row.EmployeeId } : new List<string> { row.ExecutiveId, row.EmployeeId };
                chain = OrganizationTree.Text(ids);
                _Chains[row.EmployeeId] = chain;
            }

            row.ManagerChain = chain;
            if (row.ExecutiveId.Length == 0) row.ExecutiveId = chain.Split('/', StringSplitOptions.RemoveEmptyEntries)[0];
        }

        private static RollupRow Copy(RollupRow key, string measure, string breakdown, long amount, bool estimated)
        {
            return new RollupRow
            {
                ExecutiveId = key.ExecutiveId, EmployeeId = key.EmployeeId, Duty = key.Duty, CaptainId = key.CaptainId, LoginId = key.LoginId, VesselId = key.VesselId, RevisionId = key.RevisionId,
                Measure = measure, Breakdown = breakdown, Amount = amount, Estimated = estimated
            };
        }
    }
}
