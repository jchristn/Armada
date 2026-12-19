namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Computes the values and tables of one request: one tenant, one range, one set of filters.
    /// </summary>
    internal sealed class InsightsReader
    {
        internal const string NotRolled = "No day of this range was rolled up.";

        internal InsightRollupFilter Filter { get; }

        internal DateOnly From { get; }

        internal DateOnly To { get; }

        internal TimeZoneInfo Zone { get; }

        internal OrganizationTree Tree { get; }

        internal HashSet<DateOnly> Rolled { get; } = new HashSet<DateOnly>();

        internal InsightBucketEnum Bucket { get; set; } = InsightBucketEnum.Day;

        internal int Limit { get; set; } = 50;

        // A plan that keeps rows for less time than the server does.
        internal TenantEntitlements? Plan { get; set; } = null;

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly CancellationToken _Token;
        private Dictionary<string, string>? _Names = null;

        internal InsightsReader(DatabaseDriver database, ArmadaSettings settings, InsightRollupFilter filter, DateOnly from, DateOnly to, TimeZoneInfo zone, OrganizationTree tree, CancellationToken token)
        {
            _Database = database;
            _Settings = settings;
            Filter = filter;
            From = from;
            To = to;
            Zone = zone;
            Tree = tree;
            _Token = token;
            filter.FromDay = InsightDays.Text(from);
            filter.ToDay = InsightDays.Text(to);
        }

        internal async Task<DateTime?> LoadDaysAsync()
        {
            List<RolledDay> days = await _Database.Insights.EnumerateRolledDaysAsync(Filter.TenantId, Filter.FromDay, Filter.ToDay, _Token).ConfigureAwait(false);
            foreach (RolledDay day in days) Rolled.Add(InsightDays.Read(day.Day));
            return days.Count == 0 ? null : days.Max(d => d.RolledUtc);
        }

        #region Values

        internal async Task<Dictionary<string, InsightValue>> ValuesAsync(params string[] ids)
        {
            return await ValuesAsync(Filter, From, To, ids).ConfigureAwait(false);
        }

        private async Task<Dictionary<string, InsightValue>> ValuesAsync(InsightRollupFilter filter, DateOnly from, DateOnly to, string[] ids)
        {
            InsightTally tally = new InsightTally(await SumAsync(filter, ids, false, null).ConfigureAwait(false));
            Dictionary<string, InsightValue> values = new Dictionary<string, InsightValue>(StringComparer.Ordinal);
            foreach (string id in ids) values[id] = await ValueAsync(InsightCatalog.Get(id), filter, tally, from, to).ConfigureAwait(false);
            return values;
        }

        // A value of the sums, or the reason there is none. Durations are read from the rows.
        private async Task<InsightValue> ValueAsync(InsightMeasure measure, InsightRollupFilter filter, InsightTally tally, DateOnly from, DateOnly to)
        {
            string? reason = WhyNot(measure, from, to);
            if (reason != null) return InsightNumbers.Unavailable(measure.Definition, reason);
            if (measure.Duration == null)
            {
                if (measure.Definition.Id == InsightCatalog.Employees) return await HeadcountAsync(measure, filter, from, to).ConfigureAwait(false);
                return InsightNumbers.From(measure, tally);
            }

            InsightRollupFilter days = filter.Copy();
            days.FromDay = InsightDays.Text(from);
            days.ToDay = InsightDays.Text(to);
            List<InsightDurations> measured = await _Database.Insights.MeasureAsync(measure.Duration(_Database.Insights.Sqlite), days, InsightDays.StartUtc(from, Zone), InsightDays.EndUtc(to, Zone), false, _Token).ConfigureAwait(false);
            return InsightNumbers.FromDurations(measure.Definition, measured.FirstOrDefault());
        }

        internal string? WhyNot(InsightMeasure measure, DateOnly from, DateOnly to, InsightDimensionEnum? by = null)
        {
            if (measure.Top.Length == 0 && measure.Duration == null) return "It has no history.";
            foreach (InsightDimensionEnum dimension in Filter.Dimensions().Concat(by.HasValue ? new[] { by.Value } : Array.Empty<InsightDimensionEnum>()))
                if (!measure.Supports(dimension)) return "It is not recorded by " + dimension.ToString().ToLowerInvariant() + ".";
            if (measure.Duration != null)
            {
                // The rows of a pruned day are gone, and a median of the rest would be another number.
                int kept = KeptDays(measure.Duration(_Database.Insights.Sqlite).Kept);
                DateOnly first = InsightDays.Of(DateTime.UtcNow, Zone).AddDays(1 - kept);
                return kept > 0 && from < first ? "It is measured on rows that are kept for " + kept.ToString(System.Globalization.CultureInfo.InvariantCulture) + " days, and the range begins before " + InsightDays.Text(first) + "." : null;
            }

            return InsightDays.Range(from, to).Any(Rolled.Contains) ? null : NotRolled;
        }

        private int KeptDays(InsightRowsEnum rows)
        {
            switch (rows)
            {
                case InsightRowsEnum.Work: return TenantRetentionPass.EffectiveDays(_Settings.DataRetentionDays, Plan?.RetentionDays);
                case InsightRowsEnum.Wakes: return _Settings.Retention.WakeRetentionDays;
                case InsightRowsEnum.Findings: return Plan?.FindingRetentionDays ?? 0;
                case InsightRowsEnum.Messages: return Plan?.MessageRetentionDays ?? 0;
                default: return 0;
            }
        }

        // Employees are counted on one day: adding up days would count each of them every day.
        private async Task<InsightValue> HeadcountAsync(InsightMeasure measure, InsightRollupFilter filter, DateOnly from, DateOnly to)
        {
            InsightTally tally = new InsightTally(await HeadcountsAsync(filter, from, to, null).ConfigureAwait(false));
            return InsightNumbers.From(measure, tally);
        }

        private async Task<List<InsightSum>> HeadcountsAsync(InsightRollupFilter filter, DateOnly from, DateOnly to, InsightDimensionEnum? by)
        {
            InsightRollupFilter day = filter.Copy();
            day.FromDay = day.ToDay = InsightDays.Text(Rolled.Where(d => d >= from && d <= to).Max());
            return await _Database.Insights.SumAsync(day, new[] { InsightMeasures.Present }, false, by, _Token).ConfigureAwait(false);
        }

        private Task<List<InsightSum>> SumAsync(InsightRollupFilter filter, IEnumerable<string> ids, bool byDay, InsightDimensionEnum? by)
        {
            List<string> measures = ids.SelectMany(i => InsightCatalog.Get(i).Needs()).Distinct(StringComparer.Ordinal).ToList();
            return measures.Count == 0 ? Task.FromResult(new List<InsightSum>()) : _Database.Insights.SumAsync(filter, measures, byDay, by, _Token);
        }

        #endregion

        #region Tables

        // One row per point of time.
        internal async Task TrendAsync(InsightTable table, params string[] ids)
        {
            table.Columns = ids.ToList();
            ILookup<DateOnly, InsightSum> days = (await SumAsync(Filter, ids, true, null).ConfigureAwait(false)).ToLookup(s => InsightDays.Read(s.Day));
            foreach (InsightBucketRange bucket in InsightBucketRange.Cut(From, To, Bucket))
            {
                InsightTally tally = new InsightTally(InsightDays.Range(bucket.First, bucket.Last).SelectMany(d => days[d]));
                InsightRow row = new InsightRow { Key = InsightDays.Text(bucket.First), Bucket = InsightDays.Text(bucket.First) };
                foreach (string id in ids) row.Values[id] = await ValueAsync(InsightCatalog.Get(id), Filter, tally, bucket.First, bucket.Last).ConfigureAwait(false);
                table.Rows.Add(row);
            }

            table.TotalRows = table.Rows.Count;
        }

        // One row per point of time and part, for stacked columns. Only the parts that occur in the range.
        internal async Task StackAsync(InsightTable table, string id)
        {
            InsightMeasure measure = InsightCatalog.Get(id);
            table.Columns = new List<string> { id };
            string? reason = WhyNot(measure, From, To);
            if (reason != null)
            {
                table.Note = reason;
                return;
            }

            List<InsightSum> sums = await SumAsync(Filter, new[] { id }, true, null).ConfigureAwait(false);
            List<string> parts = new InsightTally(sums).Breakdowns(measure.Top[0]);
            ILookup<DateOnly, InsightSum> days = sums.ToLookup(s => InsightDays.Read(s.Day));
            foreach (InsightBucketRange bucket in InsightBucketRange.Cut(From, To, Bucket))
            {
                InsightTally tally = new InsightTally(InsightDays.Range(bucket.First, bucket.Last).SelectMany(d => days[d]));
                bool rolled = InsightDays.Range(bucket.First, bucket.Last).Any(Rolled.Contains);
                foreach (string part in parts)
                {
                    InsightRow row = new InsightRow { Key = InsightDays.Text(bucket.First), Bucket = InsightDays.Text(bucket.First), Group = part };
                    row.Values[id] = rolled ? Part(measure, tally, part) : InsightNumbers.Unavailable(measure.Definition, NotRolled);
                    table.Rows.Add(row);
                }
            }

            table.TotalRows = table.Rows.Count;
        }

        // The same, with one part per executive, employee or other owner of the work. The largest comes first in each point of time.
        internal async Task StackByAsync(InsightTable table, InsightDimensionEnum dimension, string id)
        {
            InsightMeasure measure = InsightCatalog.Get(id);
            table.Columns = new List<string> { id };
            string? reason = WhyNot(measure, From, To);
            if (reason != null)
            {
                table.Note = reason;
                return;
            }

            List<InsightSum> sums = (await SumAsync(Filter, new[] { id }, true, dimension).ConfigureAwait(false)).Where(s => s.Key.Length > 0).ToList();
            List<string> keys = sums.GroupBy(s => s.Key, StringComparer.Ordinal).OrderByDescending(g => Summed(measure, new InsightTally(g), dimension).Value ?? 0).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).ToList();
            Dictionary<string, string> names = await NamesAsync().ConfigureAwait(false);
            foreach (InsightBucketRange bucket in InsightBucketRange.Cut(From, To, Bucket))
            {
                HashSet<DateOnly> days = InsightDays.Range(bucket.First, bucket.Last).ToHashSet();
                foreach (string key in keys)
                {
                    InsightRow row = new InsightRow { Key = InsightDays.Text(bucket.First), Bucket = InsightDays.Text(bucket.First), Group = key, Name = names.GetValueOrDefault(key) };
                    InsightTally tally = new InsightTally(sums.Where(s => s.Key == key && days.Contains(InsightDays.Read(s.Day))));
                    row.Values[id] = days.Any(Rolled.Contains) ? Summed(measure, tally, dimension) : InsightNumbers.Unavailable(measure.Definition, NotRolled);
                    table.Rows.Add(row);
                }
            }

            table.TotalRows = table.Rows.Count;
        }

        // One row per part of a count, with durations split the same way beside it.
        internal async Task PartsAsync(InsightTable table, string id, params string[] durations)
        {
            InsightMeasure measure = InsightCatalog.Get(id);
            table.Columns = new List<string> { id }.Concat(durations).ToList();
            string? reason = WhyNot(measure, From, To);
            if (reason != null)
            {
                table.Note = reason;
                return;
            }

            InsightTally tally = new InsightTally(await SumAsync(Filter, new[] { id }, false, null).ConfigureAwait(false));
            Dictionary<string, Dictionary<string, InsightDurations>> measured = new Dictionary<string, Dictionary<string, InsightDurations>>(StringComparer.Ordinal);
            foreach (string duration in durations) measured[duration] = await SplitAsync(duration).ConfigureAwait(false);
            foreach (string part in tally.Breakdowns(measure.Top[0]))
            {
                InsightRow row = new InsightRow { Key = part };
                row.Values[id] = Part(measure, tally, part);
                foreach (string duration in durations) row.Values[duration] = DurationOf(duration, measured[duration].GetValueOrDefault(part));
                table.Rows.Add(row);
            }

            Cut(table, id);
        }

        internal async Task<Dictionary<string, InsightDurations>> SplitAsync(string id)
        {
            InsightMeasure measure = InsightCatalog.Get(id);
            return WhyNot(measure, From, To) != null ? new Dictionary<string, InsightDurations>() : await SplitAsync(measure.Duration!(_Database.Insights.Sqlite)).ConfigureAwait(false);
        }

        internal async Task<Dictionary<string, InsightDurations>> SplitAsync(DurationSource source)
        {
            return (await _Database.Insights.MeasureAsync(source, Filter, InsightDays.StartUtc(From, Zone), InsightDays.EndUtc(To, Zone), true, _Token).ConfigureAwait(false)).ToDictionary(d => d.Key, StringComparer.Ordinal);
        }

        internal InsightValue DurationOf(string id, InsightDurations? measured)
        {
            InsightMeasure measure = InsightCatalog.Get(id);
            string? reason = WhyNot(measure, From, To);
            return reason != null ? InsightNumbers.Unavailable(measure.Definition, reason) : InsightNumbers.FromDurations(measure.Definition, measured);
        }

        // One row per executive, employee, captain, login, vessel, duty or revision. Sorted by the first column.
        internal async Task ByAsync(InsightTable table, InsightDimensionEnum dimension, params string[] ids)
        {
            table.Columns = ids.ToList();
            if (Rolled.Count == 0)
            {
                table.Note = NotRolled;
                return;
            }

            List<InsightSum> sums = await SumAsync(Filter, ids, false, dimension).ConfigureAwait(false);
            if (dimension == InsightDimensionEnum.Employee || ids.Contains(InsightCatalog.Employees))
            {
                // Everyone who was there has a row, also an employee with no work. Days are not added up.
                sums.RemoveAll(s => s.Measure == InsightMeasures.Present);
                sums.AddRange(await HeadcountsAsync(Filter, From, To, dimension).ConfigureAwait(false));
            }

            Dictionary<string, string> names = await NamesAsync().ConfigureAwait(false);
            foreach (IGrouping<string, InsightSum> item in sums.Where(s => s.Key.Length > 0).GroupBy(s => s.Key, StringComparer.Ordinal))
            {
                InsightTally tally = new InsightTally(item);
                InsightRow row = new InsightRow { Key = item.Key, Name = names.GetValueOrDefault(item.Key) };
                string? manager = dimension == InsightDimensionEnum.Employee ? Tree.Find(item.Key)?.ManagerId : null;
                if (manager != null && Sees(manager)) row.Group = manager;
                foreach (string id in ids) row.Values[id] = Summed(InsightCatalog.Get(id), tally, dimension);
                table.Rows.Add(row);
            }

            Cut(table, ids[0]);
        }

        // One row per manager: the sums of everyone below it, and of itself, as the tree stood on each day.
        internal async Task BySubtreeAsync(InsightTable table, params string[] ids)
        {
            table.Columns = ids.ToList();
            if (Rolled.Count == 0)
            {
                table.Note = NotRolled;
                return;
            }

            List<string> measures = ids.SelectMany(i => InsightCatalog.Get(i).Needs()).Distinct(StringComparer.Ordinal).ToList();
            Dictionary<string, InsightTally> tallies = new Dictionary<string, InsightTally>(StringComparer.Ordinal);
            Dictionary<string, string?> above = new Dictionary<string, string?>(StringComparer.Ordinal);
            HashSet<string> managers = new HashSet<string>(StringComparer.Ordinal);
            foreach (InsightSum sum in await _Database.Insights.SumByChainAsync(Filter, measures, _Token).ConfigureAwait(false))
            {
                string[] chain = sum.Key.Split('/', StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < chain.Length; i++)
                {
                    if (!tallies.TryGetValue(chain[i], out InsightTally? tally)) tallies[chain[i]] = tally = new InsightTally();
                    tally.Add(sum);
                    if (i < chain.Length - 1) managers.Add(chain[i]);
                    above[chain[i]] = i == 0 ? null : chain[i - 1];
                }
            }

            foreach (string manager in managers.Where(Sees))
            {
                InsightRow row = new InsightRow { Key = manager, Name = Tree.Find(manager)?.Name, Group = above[manager] != null && Sees(above[manager]!) ? above[manager] : null };
                foreach (string id in ids) row.Values[id] = Summed(InsightCatalog.Get(id), tallies[manager], InsightDimensionEnum.Employee);
                table.Rows.Add(row);
            }

            Cut(table, ids[0]);
        }

        // A row of a limited caller reaches up past what it sees: the chain above its team is not its to read.
        private bool Sees(string employeeId)
        {
            return Filter.SubtreeIds == null || Tree.ChainOf(employeeId).Any(Filter.SubtreeIds.Contains);
        }

        private InsightValue Summed(InsightMeasure measure, InsightTally tally, InsightDimensionEnum by)
        {
            string? reason = measure.Duration != null ? "It is not measured per row of this table." : WhyNot(measure, From, To, by);
            return reason != null ? InsightNumbers.Unavailable(measure.Definition, reason) : InsightNumbers.From(measure, tally);
        }

        private static InsightValue Part(InsightMeasure measure, InsightTally tally, string part)
        {
            InsightTerm[] one = measure.Top.Select(t => new InsightTerm(t.Measure, part)).ToArray();
            InsightValue value = InsightNumbers.Compute(measure.Definition, tally.Of(one), null);
            value.Estimated = tally.IsEstimated(one);
            return value;
        }

        internal void Cut(InsightTable table, string? sortBy)
        {
            // Work whose model has no price cost something: it goes before what is known to be cheap, so that no cut drops it.
            double unknown = sortBy == InsightCatalog.Cost ? Double.MaxValue : -1;
            if (sortBy != null)
                table.Rows = table.Rows.OrderByDescending(r => r.Values.TryGetValue(sortBy, out InsightValue? v) ? v.Value ?? unknown : -1).ThenBy(r => r.Name ?? r.Key, StringComparer.Ordinal).ThenBy(r => r.Key, StringComparer.Ordinal).ToList();
            table.TotalRows = table.Rows.Count;
            if (table.Rows.Count <= Limit) return;
            table.Dropped = table.Rows.Count - Limit;
            table.Rows = table.Rows.Take(Limit).ToList();
        }

        internal async Task<Dictionary<string, string>> NamesAsync()
        {
            if (_Names != null) return _Names;
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal) { [InsightScopes.Direct] = "Direct", [InsightScopes.Unattributed] = "Before attribution" };
            foreach (OrganizationPlace place in Tree.Places) names[place.Id] = place.Name;
            foreach (Captain captain in await _Database.Captains.EnumerateAsync(Filter.TenantId, _Token).ConfigureAwait(false)) names[captain.Id] = captain.Name;
            foreach (RuntimeLogin login in await _Database.RuntimeLogins.EnumerateAsync(Filter.TenantId, _Token).ConfigureAwait(false)) names[login.Id] = login.Name;
            foreach (Vessel vessel in await _Database.Vessels.EnumerateAsync(Filter.TenantId, _Token).ConfigureAwait(false)) names[vessel.Id] = vessel.Name;
            _Names = names;
            return names;
        }

        #endregion
    }
}
