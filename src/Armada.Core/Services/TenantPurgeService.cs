namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Hosting;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Deletes a tenant. <see cref="DeleteCascadeAsync"/> is the entity-level cascade the tenant delete has always run
    /// (black box first, then events, merge entries, missions, docks, voyages, vessels, captains, fleets,
    /// credentials, push devices, users, the tenant). <see cref="PurgeAsync"/> (2.0.0) runs that cascade and then removes
    /// every remaining row with the tenant's id from every table, the tenant's exports and its mission and captain log
    /// files, and returns a receipt of counts.
    /// </summary>
    public class TenantPurgeService
    {
        #region Public-Members

        /// <summary>
        /// Black box lifecycle hooks, so the tenant's black box entries and objects (external stores included) go first.
        /// </summary>
        public IBlackBoxLifecycleHooks? BlackBoxHooks { get; set; } = null;

        /// <summary>
        /// Export service whose files the purge deletes.
        /// </summary>
        public TenantExportService? Exports { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[TenantPurgeService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings? _Settings;
        private readonly LoggingModule? _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Server settings, for the log directories; null skips log files.</param>
        /// <param name="logging">Logging module; null logs nothing.</param>
        /// <exception cref="ArgumentNullException">The database is null.</exception>
        public TenantPurgeService(DatabaseDriver database, ArmadaSettings? settings = null, LoggingModule? logging = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings;
            _Logging = logging;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The entity-level tenant delete (DELETE /api/v1/tenants/{id} without purge).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">The tenant id is missing.</exception>
        public async Task DeleteCascadeAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            await DeleteChildrenAsync(tenantId, token).ConfigureAwait(false);
            await _Database.Tenants.DeleteAsync(tenantId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Remove every row and stored file of a tenant and return what was removed.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The receipt, or null when the tenant does not exist.</returns>
        /// <exception cref="ArgumentNullException">The tenant id is missing.</exception>
        /// <exception cref="UnauthorizedAccessException">The tenant is protected.</exception>
        public async Task<TenantPurgeReceipt?> PurgeAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            TenantMetadata? tenant = await _Database.Tenants.ReadAsync(tenantId, token).ConfigureAwait(false);
            if (tenant == null) return null;
            if (tenant.IsProtected) throw new UnauthorizedAccessException("Protected tenants cannot be purged.");

            // Count before the cascade removes the rows, so the receipt reports them.
            Dictionary<string, long> before = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (string table in TenantHostingStore.CountableTables)
            {
                long rows = await _Database.Tenants.CountRowsAsync(tenantId, table, null, null, token).ConfigureAwait(false);
                if (rows > 0) before[table] = rows;
            }
            List<string> missionIds = (await _Database.Missions.EnumerateAsync(tenantId, token).ConfigureAwait(false)).Select(m => m.Id).ToList();
            List<string> captainIds = (await _Database.Captains.EnumerateAsync(tenantId, token).ConfigureAwait(false)).Select(c => c.Id).ToList();

            // The sweep takes what the entity deletes do not know, and the tenant itself last.
            await DeleteChildrenAsync(tenantId, token).ConfigureAwait(false);
            List<TenantPurgeTableCount> swept = await _Database.Tenants.PurgeRowsAsync(tenantId, token).ConfigureAwait(false);

            TenantPurgeReceipt receipt = new TenantPurgeReceipt { TenantId = tenantId };
            foreach (KeyValuePair<string, long> pair in before) receipt.Tables.Add(new TenantPurgeTableCount { Table = pair.Key, Rows = pair.Value });
            foreach (TenantPurgeTableCount count in swept)
            {
                TenantPurgeTableCount? existing = receipt.Tables.FirstOrDefault(t => String.Equals(t.Table, count.Table, StringComparison.Ordinal));
                if (existing != null) existing.Rows = Math.Max(existing.Rows, count.Rows);
                else receipt.Tables.Add(count);
            }
            if (!receipt.Tables.Any(t => String.Equals(t.Table, "tenants", StringComparison.Ordinal)))
                receipt.Tables.Add(new TenantPurgeTableCount { Table = "tenants", Rows = 1 });
            receipt.Tables = receipt.Tables.OrderBy(t => t.Table, StringComparer.Ordinal).ToList();

            if (Exports != null) receipt.FilesDeleted += Exports.DeleteAll(tenantId);
            receipt.FilesDeleted += DeleteLogFiles(missionIds, captainIds);
            receipt.PurgedUtc = DateTime.UtcNow;
            _Logging?.Info(_Header + "purged tenant " + tenantId + ": " + receipt.Tables.Sum(t => t.Rows) + " row(s), " + receipt.FilesDeleted + " file(s)");
            return receipt;
        }

        #endregion

        #region Private-Methods

        private async Task DeleteChildrenAsync(string tenantId, CancellationToken token)
        {
            if (BlackBoxHooks != null) await BlackBoxHooks.OnTenantDeletedAsync(tenantId, token).ConfigureAwait(false);
            foreach (ArmadaEvent evt in await _Database.Events.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.Events.DeleteAsync(tenantId, evt.Id, token).ConfigureAwait(false);
            foreach (MergeEntry entry in await _Database.MergeEntries.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.MergeEntries.DeleteAsync(tenantId, entry.Id, token).ConfigureAwait(false);
            foreach (Mission mission in await _Database.Missions.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.Missions.DeleteAsync(tenantId, mission.Id, token).ConfigureAwait(false);
            foreach (Dock dock in await _Database.Docks.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.Docks.DeleteAsync(tenantId, dock.Id, token).ConfigureAwait(false);
            foreach (Voyage voyage in await _Database.Voyages.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.Voyages.DeleteAsync(voyage.Id, token).ConfigureAwait(false);
            foreach (Vessel vessel in await _Database.Vessels.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.Vessels.DeleteAsync(tenantId, vessel.Id, token).ConfigureAwait(false);
            foreach (Captain captain in await _Database.Captains.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.Captains.DeleteAsync(tenantId, captain.Id, token).ConfigureAwait(false);
            foreach (Fleet fleet in await _Database.Fleets.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.Fleets.DeleteAsync(tenantId, fleet.Id, token).ConfigureAwait(false);
            foreach (Credential cred in await _Database.Credentials.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.Credentials.DeleteAsync(tenantId, cred.Id, token).ConfigureAwait(false);
            // Deleting a mission writes an event, and an event holds the users of the tenant.
            foreach (ArmadaEvent evt in await _Database.Events.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.Events.DeleteAsync(tenantId, evt.Id, token).ConfigureAwait(false);
            await _Database.OneTimeCodes.DeleteByTenantAsync(tenantId, token).ConfigureAwait(false);
            await _Database.PushDevices.DeleteByTenantAsync(tenantId, token).ConfigureAwait(false);
            foreach (UserMaster user in await _Database.Users.EnumerateAsync(tenantId, token).ConfigureAwait(false))
                await _Database.Users.DeleteAsync(tenantId, user.Id, token).ConfigureAwait(false);

            // These name the tenant and do not go with it.
            foreach (Pipeline pipeline in (await _Database.Pipelines.EnumerateAsync(token).ConfigureAwait(false)).Where(p => String.Equals(p.TenantId, tenantId, StringComparison.Ordinal)))
                await _Database.Pipelines.DeleteAsync(pipeline.Id, token).ConfigureAwait(false);
            foreach (PromptTemplate template in (await _Database.PromptTemplates.EnumerateAsync(token).ConfigureAwait(false)).Where(t => String.Equals(t.TenantId, tenantId, StringComparison.Ordinal)))
                await _Database.PromptTemplates.DeleteAsync(template.Id, token).ConfigureAwait(false);
        }

        private int DeleteLogFiles(List<string> missionIds, List<string> captainIds)
        {
            if (_Settings == null) return 0;
            ArmadaLogPaths paths = new ArmadaLogPaths(_Settings.LogDirectory);
            List<string> folders = new List<string>
            {
                paths.MissionsDirectory,
                paths.CaptainsDirectory,
                Path.Combine(_Settings.LogDirectory, "diffs"),
                Path.Combine(_Settings.LogDirectory, "instructions"),
                Path.Combine(_Settings.LogDirectory, "final-messages")
            };
            HashSet<string> ids = new HashSet<string>(missionIds.Concat(captainIds), StringComparer.Ordinal);
            if (ids.Count == 0) return 0;
            int deleted = 0;
            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder)) continue;
                foreach (string file in Directory.EnumerateFiles(folder))
                {
                    string name = Path.GetFileName(file);
                    int cut = name.IndexOfAny(new[] { '.', '-' }, 4);
                    string stem = cut > 0 ? name.Substring(0, cut) : name;
                    if (!ids.Contains(stem) && !ids.Contains(Path.GetFileNameWithoutExtension(name))) continue;
                    try
                    {
                        File.Delete(file);
                        deleted++;
                    }
                    catch (IOException ex)
                    {
                        _Logging?.Warn(_Header + "could not delete " + file + ": " + ex.Message);
                    }
                }
            }
            return deleted;
        }

        #endregion
    }
}
