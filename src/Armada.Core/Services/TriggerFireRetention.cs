namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Deletes fires of triggers older than <see cref="RetentionSettings.TriggerFireRetentionDays"/>. A fire that still waits
    /// for its batch is kept.
    /// </summary>
    public sealed class TriggerFireRetention : IRetentionRule
    {
        private readonly DatabaseDriver _Database;

        /// <inheritdoc />
        public string Name { get; } = "trigger fire";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public TriggerFireRetention(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<int> PruneAsync(RetentionSettings settings, DateTime nowUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (settings.TriggerFireRetentionDays <= 0) return 0;
            return await _Database.TriggerFires.DeleteBeforeAsync(nowUtc.AddDays(-settings.TriggerFireRetentionDays), token).ConfigureAwait(false);
        }
    }
}
