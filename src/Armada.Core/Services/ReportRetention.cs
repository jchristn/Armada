namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Deletes archived reports and briefs once <see cref="RetentionSettings.ReportDeleteAfterDays"/> is set. A report is
    /// archived by its age alone (<see cref="RetentionSettings.ReportArchiveAfterDays"/>): the lists leave it out unless they
    /// name dates, and it can still be read. A report that is not archived yet is never deleted.
    /// </summary>
    public sealed class ReportRetention : IRetentionRule
    {
        private readonly DatabaseDriver _Database;

        /// <inheritdoc />
        public string Name { get; } = "report";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public ReportRetention(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// The instant before which reports are archived, or null when none are.
        /// </summary>
        /// <param name="settings">Retention settings.</param>
        /// <param name="nowUtc">Now.</param>
        /// <returns>The instant.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public static DateTime? ArchivedBefore(RetentionSettings settings, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(settings);
            return settings.ReportArchiveAfterDays <= 0 ? null : nowUtc.AddDays(-settings.ReportArchiveAfterDays);
        }

        /// <inheritdoc />
        public async Task<int> PruneAsync(RetentionSettings settings, DateTime nowUtc, CancellationToken token = default)
        {
            DateTime? archived = ArchivedBefore(settings, nowUtc);
            if (archived == null || settings.ReportDeleteAfterDays <= 0) return 0;
            DateTime cutoff = nowUtc.AddDays(-settings.ReportDeleteAfterDays);
            return await _Database.Reports.DeleteBeforeAsync(cutoff < archived.Value ? cutoff : archived.Value, token).ConfigureAwait(false);
        }
    }
}
