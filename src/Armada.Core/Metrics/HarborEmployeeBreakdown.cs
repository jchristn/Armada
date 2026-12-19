namespace Armada.Core.Metrics
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Splits a Harbor's jobs and token usage by employee (AG-9.19). Pure, like <see cref="HarborMetricsBuilder"/>. Every job and
    /// record is counted in exactly one entry, so the entries add up to the Harbor's own totals.
    /// </summary>
    internal static class HarborEmployeeBreakdown
    {
        private const string _Nobody = "";
        private const string _Others = "\n";

        /// <summary>
        /// Build the entries: most seat time first, then most tokens, with Others last.
        /// </summary>
        /// <param name="layout">Window.</param>
        /// <param name="jobs">Jobs that were active or ended in the window.</param>
        /// <param name="records">Token usage the caller may see.</param>
        /// <param name="names">Employees the caller may see by name.</param>
        /// <param name="nowUtc">Current time (UTC).</param>
        /// <returns>The entries.</returns>
        internal static List<HarborEmployeeMetrics> Build(TimeBucketLayout layout, List<HarborJobRecord> jobs, List<TokenUsageRecord> records, HarborEmployeeNames names, DateTime nowUtc)
        {
            List<HarborEmployeeMetrics> result = new List<HarborEmployeeMetrics>();
            if (names.Withheld != null) return result;

            List<HarborJobRecord> counted = jobs.Where(j => j != null && (!j.EndedUtc.HasValue || layout.IndexOf(j.EndedUtc.Value) >= 0 || SeatMs(layout, j, nowUtc) > 0)).ToList();
            List<TokenUsageRecord> used = records.Where(r => r != null && layout.IndexOf(r.CreatedUtc) >= 0).ToList();
            Dictionary<string, long> seats = counted.GroupBy(j => KeyOf(j, names), StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Sum(j => SeatMs(layout, j, nowUtc)), StringComparer.Ordinal);
            Dictionary<string, long> tokens = used.GroupBy(r => KeyOf(r, names), StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Sum(r => r.TotalTokens), StringComparer.Ordinal);

            List<string> listed = seats.Keys.Union(tokens.Keys, StringComparer.Ordinal).Where(k => k != _Others)
                .OrderByDescending(k => seats.GetValueOrDefault(k)).ThenByDescending(k => tokens.GetValueOrDefault(k)).ThenBy(k => k == _Nobody ? _Nobody : names.Names[k], StringComparer.OrdinalIgnoreCase).ThenBy(k => k, StringComparer.Ordinal)
                .ToList();
            bool others = seats.ContainsKey(_Others) || tokens.ContainsKey(_Others);
            if (listed.Count + (others ? 1 : 0) > HarborMetricsRanges.MaxEmployees) listed = listed.Take(HarborMetricsRanges.MaxEmployees - 1).ToList();

            HashSet<string> apart = new HashSet<string>(listed, StringComparer.Ordinal);
            ILookup<string, HarborJobRecord> jobsOf = counted.ToLookup(j => Listed(KeyOf(j, names), apart), StringComparer.Ordinal);
            ILookup<string, TokenUsageRecord> tokensOf = used.ToLookup(r => Listed(KeyOf(r, names), apart), StringComparer.Ordinal);
            foreach (string key in listed)
            {
                HarborEmployeeMetrics entry = Entry(layout, jobsOf[key].ToList(), tokensOf[key], nowUtc);
                entry.EmployeeId = key == _Nobody ? null : key;
                entry.EmployeeName = key == _Nobody ? "No employee" : names.Names[key];
                entry.IsUnattributed = key == _Nobody;
                result.Add(entry);
            }

            if (jobsOf.Contains(_Others) || tokensOf.Contains(_Others))
            {
                HarborEmployeeMetrics entry = Entry(layout, jobsOf[_Others].ToList(), tokensOf[_Others], nowUtc);
                entry.EmployeeName = "Others";
                entry.IsOther = true;
                entry.EmployeeCount = jobsOf[_Others].Cast<IAttributedRecord>().Concat(tokensOf[_Others]).Select(r => r.EmployeeId ?? _Nobody).Distinct(StringComparer.Ordinal).Count();
                result.Add(entry);
            }

            return result;
        }

        private static string KeyOf(IAttributedRecord record, HarborEmployeeNames names)
        {
            if (String.IsNullOrEmpty(record.EmployeeId)) return names.IncludesUnattributed ? _Nobody : _Others;
            return names.Names.ContainsKey(record.EmployeeId) ? record.EmployeeId : _Others;
        }

        private static string Listed(string key, HashSet<string> apart)
        {
            return apart.Contains(key) ? key : _Others;
        }

        private static long SeatMs(TimeBucketLayout layout, HarborJobRecord job, DateTime nowUtc)
        {
            DateTime start = job.StartedUtc ?? job.LaunchedUtc;
            DateTime end = job.EndedUtc ?? nowUtc;
            if (start < layout.FromUtc) start = layout.FromUtc;
            if (end > nowUtc) end = nowUtc;
            return end > start ? (long)(end - start).TotalMilliseconds : 0;
        }

        private static HarborEmployeeMetrics Entry(TimeBucketLayout layout, List<HarborJobRecord> jobs, IEnumerable<TokenUsageRecord> records, DateTime nowUtc)
        {
            List<ConcurrencyBucket> seats = ConcurrencyProfile.Build(layout, jobs.Select(j => new TimeInterval(j.StartedUtc ?? j.LaunchedUtc, j.EndedUtc)), nowUtc);
            List<HarborJobRecord> ended = jobs.Where(j => j.EndedUtc.HasValue && layout.IndexOf(j.EndedUtc.Value) >= 0).ToList();
            HarborLaunchSpeed speed = HarborMetricsBuilder.BuildSpeed(layout, String.Empty, ended);
            HarborEmployeeMetrics entry = new HarborEmployeeMetrics
            {
                JobCount = ended.Count,
                Running = jobs.Count(j => !j.EndedUtc.HasValue),
                SeatMs = jobs.Sum(j => SeatMs(layout, j, nowUtc)),
                PeakSeats = seats.Max(b => b.Peak),
                AverageSeatsByBucket = seats.Select(b => b.Average).ToList(),
                TotalTokensByBucket = Enumerable.Repeat(0L, layout.BucketCount).ToList(),
                FirstOutputCount = speed.FirstOutputCount,
                FirstOutputMedianMs = speed.FirstOutputMedianMs,
                FirstOutputP95Ms = speed.FirstOutputCount < HarborMetricsRanges.MinPercentileSamples ? null : speed.FirstOutputP95Ms,
                FirstOutputMedianMsByBucket = speed.FirstOutputMedianMsByBucket
            };
            foreach (TokenUsageRecord record in records)
            {
                entry.TokenRecordCount++;
                if (record.Estimated) entry.EstimatedCount++;
                entry.InputTokens += record.InputTokens;
                entry.OutputTokens += record.OutputTokens;
                entry.CachedTokens += record.CachedTokens;
                entry.TotalTokens += record.TotalTokens;
                entry.TotalTokensByBucket[layout.IndexOf(record.CreatedUtc)] += record.TotalTokens;
            }

            return entry;
        }
    }
}
