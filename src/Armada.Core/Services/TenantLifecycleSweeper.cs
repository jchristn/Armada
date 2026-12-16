namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Periodic hosted-platform housekeeping (1.8.0): purges tenants in PendingDeletion whose deletion time has passed,
    /// deletes tenant creation idempotency records older than 24 hours, and deletes expired export archives.
    /// </summary>
    public class TenantLifecycleSweeper
    {
        #region Public-Members

        /// <summary>
        /// How often the Admiral runs <see cref="TickAsync"/>.
        /// </summary>
        public static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

        /// <summary>
        /// How long tenant creation idempotency records are kept.
        /// </summary>
        public static readonly TimeSpan CreateRecordRetention = TimeSpan.FromHours(24);

        #endregion

        #region Private-Members

        private readonly string _Header = "[TenantLifecycleSweeper] ";
        private readonly DatabaseDriver _Database;
        private readonly TenantPurgeService _Purge;
        private readonly TenantExportService _Exports;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="purge">Purge service.</param>
        /// <param name="exports">Export service.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public TenantLifecycleSweeper(DatabaseDriver database, TenantPurgeService purge, TenantExportService exports, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Purge = purge ?? throw new ArgumentNullException(nameof(purge));
            _Exports = exports ?? throw new ArgumentNullException(nameof(exports));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run one pass. Each step's failure is logged and does not stop the others.
        /// </summary>
        /// <param name="nowUtc">The current time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tenants purged in this pass.</returns>
        public async Task<int> TickAsync(DateTime nowUtc, CancellationToken token = default)
        {
            int purged = 0;
            try
            {
                List<TenantMetadata> pending = await _Database.Tenants.EnumerateByStateAsync(TenantStateEnum.PendingDeletion, token).ConfigureAwait(false);
                foreach (TenantMetadata tenant in pending)
                {
                    if (tenant.IsProtected || !tenant.DeletionScheduledUtc.HasValue || tenant.DeletionScheduledUtc.Value > nowUtc) continue;
                    try
                    {
                        TenantPurgeReceipt? receipt = await _Purge.PurgeAsync(tenant.Id, token).ConfigureAwait(false);
                        if (receipt != null) purged++;
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException))
                    {
                        _Logging.Warn(_Header + "purging tenant " + tenant.Id + " failed; it is retried next pass: " + ex.Message);
                    }
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "listing tenants pending deletion failed: " + ex.Message);
            }

            try
            {
                await _Database.Tenants.PruneCreateRecordsAsync(nowUtc - CreateRecordRetention, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "pruning tenant creation records failed: " + ex.Message);
            }

            try
            {
                await _Exports.ExpireAsync(token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "expiring exports failed: " + ex.Message);
            }
            return purged;
        }

        #endregion
    }
}
