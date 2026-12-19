namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The quiet message threads and finished consults of a tenant, as its plan keeps them (AG-7.17). The server itself keeps them
    /// for good.
    /// </summary>
    public sealed class RetainedMessages : ITenantRetainedRecords
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public RetainedMessages(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public TenantRetentionKindEnum Kind => TenantRetentionKindEnum.Messages;

        /// <inheritdoc />
        public int ServerDays => 0;

        /// <inheritdoc />
        public async Task<int> DeleteBeforeAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default)
        {
            return await _Database.AgentMessages.DeleteQuietAsync(tenantId, beforeUtc, token).ConfigureAwait(false)
                + await _Database.Consults.DeleteFinishedAsync(tenantId, beforeUtc, token).ConfigureAwait(false);
        }
    }
}
