namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Deletes finished deliveries to notification endpoints older than
    /// <see cref="RetentionSettings.NotificationDeliveryRetentionDays"/>. One that still waits to be sent is kept.
    /// </summary>
    public sealed class NotificationDeliveryRetention : IRetentionRule
    {
        private readonly DatabaseDriver _Database;

        /// <inheritdoc />
        public string Name { get; } = "notification delivery";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public NotificationDeliveryRetention(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<int> PruneAsync(RetentionSettings settings, DateTime nowUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (settings.NotificationDeliveryRetentionDays <= 0) return 0;
            return await _Database.NotificationDeliveries.DeleteFinishedBeforeAsync(nowUtc.AddDays(-settings.NotificationDeliveryRetentionDays), token).ConfigureAwait(false);
        }
    }
}
