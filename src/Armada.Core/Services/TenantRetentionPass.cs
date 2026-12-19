namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Applies each tenant's entitlement <c>RetentionDays</c> (2.0.0): a tenant whose plan keeps finished work for
    /// fewer days than the server's <c>DataRetentionDays</c> (or any days, when server expiry is off) gets a data expiry
    /// pass of its own at its shorter cutoff. A longer plan retention never extends the server's.
    /// </summary>
    public class TenantRetentionPass
    {
        #region Public-Members

        /// <summary>
        /// Records with a retention of their own in a tenant's entitlements: findings (FindingRetentionDays) and messages
        /// (MessageRetentionDays). Add one for each kind at startup.
        /// </summary>
        public IList<ITenantRetainedRecords> Retained { get; } = new List<ITenantRetainedRecords>();

        #endregion

        #region Private-Members

        private readonly string _Header = "[TenantRetentionPass] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings (database connection and DataRetentionDays, read on every run).</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public TenantRetentionPass(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The retention a tenant's data actually gets: the shorter of the server's and the plan's, where 0 or null
        /// means no limit.
        /// </summary>
        /// <param name="serverDays">Server DataRetentionDays (0 disables expiry).</param>
        /// <param name="planDays">Entitlement RetentionDays, or null.</param>
        /// <returns>Days, or 0 for no expiry.</returns>
        public static int EffectiveDays(int serverDays, int? planDays)
        {
            if (!planDays.HasValue || planDays.Value <= 0) return serverDays;
            if (serverDays <= 0) return planDays.Value;
            return Math.Min(serverDays, planDays.Value);
        }

        /// <summary>
        /// Run a pass for every tenant whose plan retention is shorter than the server's. Each tenant's failure is
        /// logged and does not stop the others.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows deleted.</returns>
        public async Task<int> RunAsync(CancellationToken token = default)
        {
            int deleted = 0;
            List<TenantMetadata> tenants = await _Database.Tenants.EnumerateAsync(token).ConfigureAwait(false);
            foreach (TenantMetadata tenant in tenants)
            {
                token.ThrowIfCancellationRequested();
                TenantEntitlements? entitlements = await _Database.Tenants.ReadEntitlementsAsync(tenant.Id, token).ConfigureAwait(false);
                deleted += await RunRetainedAsync(tenant.Id, entitlements, token).ConfigureAwait(false);
                int days = EffectiveDays(_Settings.DataRetentionDays, entitlements?.RetentionDays);
                if (days <= 0 || days == _Settings.DataRetentionDays) continue;
                try
                {
                    DataExpiryService expiry = new DataExpiryService(_Logging, _Settings.Database, days) { TenantId = tenant.Id };
                    deleted += await expiry.PurgeExpiredDataAsync(token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "retention pass for tenant " + tenant.Id + " failed: " + ex.Message);
                }
            }
            return deleted;
        }

        /// <summary>
        /// Days a plan keeps one kind of record, or null when it says nothing.
        /// </summary>
        /// <param name="entitlements">Entitlements, or null.</param>
        /// <param name="kind">Kind of record.</param>
        /// <returns>The days, or null.</returns>
        public static int? PlanDays(TenantEntitlements? entitlements, TenantRetentionKindEnum kind)
        {
            if (kind == TenantRetentionKindEnum.Rollups) return entitlements?.RetentionDays;
            return kind == TenantRetentionKindEnum.Findings ? entitlements?.FindingRetentionDays : entitlements?.MessageRetentionDays;
        }

        #endregion

        #region Private-Methods

        // The server's own pass deletes what is older than its limit for every tenant. This one does the rest of a shorter plan.
        private async Task<int> RunRetainedAsync(string tenantId, TenantEntitlements? entitlements, CancellationToken token)
        {
            int deleted = 0;
            foreach (ITenantRetainedRecords records in Retained)
            {
                int days = EffectiveDays(records.ServerDays, PlanDays(entitlements, records.Kind));
                if (days <= 0 || days == records.ServerDays) continue;
                try
                {
                    deleted += await records.DeleteBeforeAsync(tenantId, DateTime.UtcNow.AddDays(-days), token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + records.Kind + " retention for tenant " + tenantId + " failed: " + ex.Message);
                }
            }
            return deleted;
        }

        #endregion
    }
}
