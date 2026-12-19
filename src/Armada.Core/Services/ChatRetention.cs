namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Deletes what chats leave behind: handled events after <see cref="RetentionSettings.TriggerFireRetentionDays"/>, and finished
    /// posts after <see cref="RetentionSettings.NotificationDeliveryRetentionDays"/>. The conversations themselves are not touched.
    /// </summary>
    public sealed class ChatRetention : IRetentionRule
    {
        private readonly DatabaseDriver _Database;

        /// <inheritdoc />
        public string Name { get; } = "chat record";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public ChatRetention(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<int> PruneAsync(RetentionSettings settings, DateTime nowUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(settings);
            int deleted = 0;
            if (settings.TriggerFireRetentionDays > 0) deleted += await _Database.ChatEvents.DeleteBeforeAsync(nowUtc.AddDays(-settings.TriggerFireRetentionDays), token).ConfigureAwait(false);
            if (settings.NotificationDeliveryRetentionDays > 0) deleted += await _Database.ChatPosts.DeleteFinishedBeforeAsync(nowUtc.AddDays(-settings.NotificationDeliveryRetentionDays), token).ConfigureAwait(false);
            return deleted;
        }
    }
}
