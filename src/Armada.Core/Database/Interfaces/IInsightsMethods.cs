namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;

    /// <summary>
    /// The daily rollups, the summaries of lineages, and the reads of the rows behind them.
    /// </summary>
    internal interface IInsightsMethods
    {
        // Which SQL the sources and the durations are written in: true for SQLite.
        bool Sqlite { get; }

        Task<List<OrganizationPlace>> EnumeratePlacesAsync(string tenantId, CancellationToken token = default);

        Task<List<RollupRow>> CollectAsync(string tenantId, RollupSource source, DateTime fromUtc, DateTime toUtc, int reworkLimit, CancellationToken token = default);

        Task<List<InsightUsageRow>> CollectUsageAsync(string tenantId, DateTime fromUtc, DateTime toUtc, CancellationToken token = default);

        Task<List<InsightUsageRow>> CollectLineageUsageAsync(string lineageId, bool wholeRoot, CancellationToken token = default);

        // Chains already stored for a day, by employee: a past day keeps the tree it had.
        Task<Dictionary<string, string>> ReadChainsAsync(string tenantId, string day, CancellationToken token = default);

        Task ReplaceDayAsync(string tenantId, string day, string timeZone, DateTime rolledUtc, List<RollupRow> employees, List<RollupRow> organizations, CancellationToken token = default);

        Task<List<RolledDay>> EnumerateRolledDaysAsync(string tenantId, string fromDay, string toDay, CancellationToken token = default);

        // Times of the findings that changed since a moment, so that their days are rolled up again.
        Task<List<DateTime>> EnumerateChangedFindingsAsync(string tenantId, DateTime sinceUtc, DateTime createdAfterUtc, CancellationToken token = default);

        Task<DateTime?> ReadLatestRollupAsync(string table, string? tenantId, CancellationToken token = default);

        Task<List<InsightSum>> SumAsync(InsightRollupFilter filter, IReadOnlyList<string> measures, bool byDay, InsightDimensionEnum? by, CancellationToken token = default);

        // Like SumAsync, keyed by the chain of managers of the day, for sums of subtrees.
        Task<List<InsightSum>> SumByChainAsync(InsightRollupFilter filter, IReadOnlyList<string> measures, CancellationToken token = default);

        Task<List<InsightDurations>> MeasureAsync(DurationSource source, InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc, bool split, CancellationToken token = default);

        // Minute of each counted act, with how many fell in it.
        Task<List<InsightSum>> EnumerateActMinutesAsync(DurationSource source, InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc, CancellationToken token = default);

        // Releases that ended, newest first.
        Task<List<InsightItem>> EnumerateReleasesAsync(InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc, int limit, CancellationToken token = default);

        // Revisions after the first one, newest first.
        Task<List<InsightItem>> EnumerateRetunesAsync(InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc, int limit, CancellationToken token = default);

        Task<EnumerationResult<LineageTimelineEntry>> EnumerateTimelineAsync(string lineageId, bool wholeRoot, EnumerationQuery query, CancellationToken token = default);

        Task<List<string>> EnumerateLineagesToSummarizeAsync(string tenantId, DateTime closedSinceUtc, int limit, CancellationToken token = default);

        Task<DateTime?> ReadOldestUnsummarizedAsync(DateTime closedSinceUtc, CancellationToken token = default);

        Task CountLineageAsync(LineageSummary summary, CancellationToken token = default);

        Task SaveSummaryAsync(LineageSummary summary, CancellationToken token = default);

        Task<LineageSummary?> ReadSummaryAsync(string tenantId, string lineageId, CancellationToken token = default);

        Task<List<LineageSummary>> EnumerateSummariesAsync(InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc, int limit, CancellationToken token = default);

        Task<long> CountRemoteTasksAsync(string tenantId, DateTime fromUtc, DateTime toUtc, CancellationToken token = default);

        Task<int> DeleteBeforeAsync(string? tenantId, DateTime beforeUtc, CancellationToken token = default);
    }
}
