namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The closed findings of a tenant, with their history and disputes, as its plan keeps them (AG-7.17). The server itself keeps
    /// findings for good: a reviewer's record is computed from them.
    /// </summary>
    public sealed class RetainedFindings : ITenantRetainedRecords
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public RetainedFindings(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public TenantRetentionKindEnum Kind => TenantRetentionKindEnum.Findings;

        /// <inheritdoc />
        public int ServerDays => 0;

        /// <inheritdoc />
        public Task<int> DeleteBeforeAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default)
        {
            return _Database.Findings.DeleteClosedAsync(tenantId, beforeUtc, token);
        }
    }
}
