namespace Armada.Core.Services.Insights
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Deletes rollups and lineage summaries past insights.rollupRetentionDays, and earlier for a tenant whose plan keeps
    /// data for less time.
    /// </summary>
    public sealed class RollupRetention : IRetentionRule, ITenantRetainedRecords
    {
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RollupRetention(DatabaseDriver database, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <inheritdoc />
        public string Name => "insights rollup";

        /// <inheritdoc />
        public TenantRetentionKindEnum Kind => TenantRetentionKindEnum.Rollups;

        /// <inheritdoc />
        public int ServerDays => _Settings.Insights.RollupRetentionDays;

        /// <inheritdoc />
        public Task<int> PruneAsync(RetentionSettings settings, DateTime nowUtc, CancellationToken token = default)
        {
            return _Database.Insights.DeleteBeforeAsync(null, nowUtc.AddDays(-ServerDays), token);
        }

        /// <inheritdoc />
        public Task<int> DeleteBeforeAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Database.Insights.DeleteBeforeAsync(tenantId, beforeUtc, token);
        }
    }
}
