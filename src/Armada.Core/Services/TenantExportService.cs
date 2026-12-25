namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Writes a tenant's data to a zip for the owner to download (2.0.0). Each export is a folder entry under
    /// <c>&lt;data&gt;/exports/&lt;tenantId&gt;/</c>: the archive (<c>&lt;id&gt;.zip</c>) and its status
    /// (<c>&lt;id&gt;.json</c>). Users are redacted (no password hashes) and credentials carry no bearer tokens. An
    /// archive is deleted 7 days after it completes. One export runs per tenant at a time.
    /// </summary>
    public class TenantExportService
    {
        #region Public-Members

        /// <summary>
        /// How long a completed archive is kept.
        /// </summary>
        public static readonly TimeSpan Retention = TimeSpan.FromDays(7);

        /// <summary>
        /// Folder that holds every tenant's exports.
        /// </summary>
        public string ExportRoot => Path.Combine(_Settings.DataDirectory, "exports");

        #endregion

        #region Private-Members

        private readonly string _Header = "[TenantExportService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly ConcurrentDictionary<string, Task> _Running = new ConcurrentDictionary<string, Task>(StringComparer.Ordinal);
        private readonly SemaphoreSlim _StatusLock = new SemaphoreSlim(1, 1);
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { WriteIndented = true };
        private const int _ReplaceAttempts = 100;
        private static readonly TimeSpan _ReplaceRetryDelay = TimeSpan.FromMilliseconds(50);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Server settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public TenantExportService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start an export of a tenant's data. When one is already pending or running for the tenant, that one is
        /// returned instead of starting another.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="requestedByUserId">Who asked.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The export.</returns>
        /// <exception cref="ArgumentNullException">The tenant id is missing.</exception>
        public async Task<TenantExport> StartAsync(string tenantId, string? requestedByUserId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<TenantExport> existing = await ListAsync(tenantId, token).ConfigureAwait(false);
            TenantExport? active = existing.FirstOrDefault(e => e.Status == TenantExportStatusEnum.Pending || e.Status == TenantExportStatusEnum.Running);
            if (active != null && _Running.ContainsKey(active.Id)) return active;

            TenantExport export = new TenantExport { TenantId = tenantId, RequestedByUserId = requestedByUserId };

            // Counted as running before its Pending status exists, so no reader takes it for one a restart left behind.
            _Running[export.Id] = Task.CompletedTask;
            try
            {
                await WriteStatusAsync(export, token).ConfigureAwait(false);
            }
            catch
            {
                _Running.TryRemove(export.Id, out Task? _);
                throw;
            }

            Task run = Task.Run(() => RunAsync(export), CancellationToken.None);
            _Running[export.Id] = run;
            _ = run.ContinueWith(t => _Running.TryRemove(export.Id, out Task? _), TaskScheduler.Default);
            return export;
        }

        /// <summary>
        /// The tenant's exports, newest first. Exports past their expiry are reported Expired.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Exports.</returns>
        /// <exception cref="ArgumentNullException">The tenant id is missing.</exception>
        public async Task<List<TenantExport>> ListAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<TenantExport> results = new List<TenantExport>();
            string folder = TenantFolder(tenantId);
            if (!Directory.Exists(folder)) return results;
            foreach (string path in Directory.GetFiles(folder, "tex_*.json"))
            {
                TenantExport? export = await ReadCurrentAsync(path, token).ConfigureAwait(false);
                if (export != null && String.Equals(export.TenantId, tenantId, StringComparison.Ordinal)) results.Add(export);
            }
            return results.OrderByDescending(e => e.CreatedUtc).ToList();
        }

        /// <summary>
        /// One export, or null.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="exportId">Export id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The export or null.</returns>
        /// <exception cref="ArgumentNullException">An id is missing.</exception>
        public async Task<TenantExport?> ReadAsync(string tenantId, string exportId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(exportId)) throw new ArgumentNullException(nameof(exportId));
            if (!IsSafeId(exportId)) return null;
            string path = Path.Combine(TenantFolder(tenantId), exportId + ".json");
            if (!File.Exists(path)) return null;
            TenantExport? export = await ReadCurrentAsync(path, token).ConfigureAwait(false);
            if (export == null || !String.Equals(export.TenantId, tenantId, StringComparison.Ordinal)) return null;
            return export;
        }

        /// <summary>
        /// Path of a completed, unexpired archive, or null.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="exportId">Export id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The archive path or null.</returns>
        /// <exception cref="ArgumentNullException">An id is missing.</exception>
        public async Task<string?> GetArchivePathAsync(string tenantId, string exportId, CancellationToken token = default)
        {
            TenantExport? export = await ReadAsync(tenantId, exportId, token).ConfigureAwait(false);
            if (export == null || export.Status != TenantExportStatusEnum.Completed) return null;
            string path = Path.Combine(TenantFolder(tenantId), exportId + ".zip");
            return File.Exists(path) ? path : null;
        }

        /// <summary>
        /// Delete the archives of every export past its expiry, across tenants. Returns how many were deleted.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Archives deleted.</returns>
        public async Task<int> ExpireAsync(CancellationToken token = default)
        {
            int deleted = 0;
            if (!Directory.Exists(ExportRoot)) return 0;
            foreach (string folder in Directory.GetDirectories(ExportRoot))
            {
                foreach (string path in Directory.GetFiles(folder, "tex_*.json"))
                {
                    TenantExport? export = await ReadStatusFileAsync(path, token).ConfigureAwait(false);
                    if (export == null || export.Status != TenantExportStatusEnum.Completed) continue;
                    if (!export.ExpiresUtc.HasValue || export.ExpiresUtc.Value > DateTime.UtcNow) continue;
                    string archive = Path.ChangeExtension(path, ".zip");
                    if (File.Exists(archive)) { File.Delete(archive); deleted++; }
                    export.Status = TenantExportStatusEnum.Expired;
                    await WriteStatusAsync(export, token).ConfigureAwait(false);
                }
            }
            if (deleted > 0) _Logging.Info(_Header + "deleted " + deleted + " expired export archive(s)");
            return deleted;
        }

        /// <summary>
        /// Delete every export file of a tenant (used by the purge). Returns how many files were deleted.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <returns>Files deleted.</returns>
        /// <exception cref="ArgumentNullException">The tenant id is missing.</exception>
        public int DeleteAll(string tenantId)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            string folder = TenantFolder(tenantId);
            if (!Directory.Exists(folder)) return 0;
            int count = Directory.GetFiles(folder).Length;
            Directory.Delete(folder, true);
            return count;
        }

        #endregion

        #region Private-Methods

        private async Task RunAsync(TenantExport export)
        {
            string folder = TenantFolder(export.TenantId);
            string archive = Path.Combine(folder, export.Id + ".zip");
            string partial = archive + ".partial";
            try
            {
                export.Status = TenantExportStatusEnum.Running;
                await WriteStatusAsync(export, CancellationToken.None).ConfigureAwait(false);

                TenantExportManifest manifest = new TenantExportManifest { TenantId = export.TenantId, ExportId = export.Id, ArmadaVersion = Constants.ProductVersion };
                using (FileStream file = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None))
                using (ZipArchive zip = new ZipArchive(file, ZipArchiveMode.Create))
                {
                    string tenantId = export.TenantId;
                    TenantMetadata? tenant = await _Database.Tenants.ReadAsync(tenantId).ConfigureAwait(false);
                    await AddAsync(zip, manifest, "tenant.json", tenant == null ? new List<TenantMetadata>() : new List<TenantMetadata> { tenant }).ConfigureAwait(false);
                    List<UserMaster> users = (await _Database.Users.EnumerateAsync(tenantId).ConfigureAwait(false)).Select(UserMaster.Redact).ToList();
                    await AddAsync(zip, manifest, "users.json", users).ConfigureAwait(false);
                    List<Credential> credentials = (await _Database.Credentials.EnumerateAsync(tenantId).ConfigureAwait(false)).Where(c => c.Kind != CredentialKindEnum.Session).Select(Credential.Redact).ToList();
                    await AddAsync(zip, manifest, "credentials.json", credentials).ConfigureAwait(false);
                    await AddAsync(zip, manifest, "fleets.json", await _Database.Fleets.EnumerateAsync(tenantId).ConfigureAwait(false)).ConfigureAwait(false);
                    await AddAsync(zip, manifest, "vessels.json", await _Database.Vessels.EnumerateAsync(tenantId).ConfigureAwait(false)).ConfigureAwait(false);
                    await AddAsync(zip, manifest, "captains.json", await _Database.Captains.EnumerateAsync(tenantId).ConfigureAwait(false)).ConfigureAwait(false);
                    await AddAsync(zip, manifest, "harbors.json", await _Database.Harbors.EnumerateAsync(tenantId).ConfigureAwait(false)).ConfigureAwait(false);
                    await AddAsync(zip, manifest, "voyages.json", await _Database.Voyages.EnumerateAsync(tenantId).ConfigureAwait(false)).ConfigureAwait(false);
                    await AddAsync(zip, manifest, "missions.json", await _Database.Missions.EnumerateAsync(tenantId).ConfigureAwait(false)).ConfigureAwait(false);
                    await AddAsync(zip, manifest, "events.json", await _Database.Events.EnumerateAsync(tenantId).ConfigureAwait(false)).ConfigureAwait(false);
                    List<Employee> employees = await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId)).ConfigureAwait(false);
                    await AddAsync(zip, manifest, "employees.json", employees).ConfigureAwait(false);
                    List<Pipeline> pipelines = (await _Database.Pipelines.EnumerateAsync().ConfigureAwait(false)).Where(p => String.Equals(p.TenantId, tenantId, StringComparison.Ordinal)).ToList();
                    await AddAsync(zip, manifest, "pipelines.json", pipelines).ConfigureAwait(false);
                    TenantEntitlements? entitlements = await _Database.Tenants.ReadEntitlementsAsync(tenantId).ConfigureAwait(false);
                    await AddAsync(zip, manifest, "entitlements.json", entitlements == null ? new List<TenantEntitlements>() : new List<TenantEntitlements> { entitlements }).ConfigureAwait(false);

                    manifest.CreatedUtc = DateTime.UtcNow;
                    ZipArchiveEntry manifestEntry = zip.CreateEntry("manifest.json", CompressionLevel.Optimal);
                    using (Stream stream = manifestEntry.Open())
                    {
                        await JsonSerializer.SerializeAsync(stream, manifest, _Json).ConfigureAwait(false);
                    }
                }

                File.Move(partial, archive, true);
                export.Status = TenantExportStatusEnum.Completed;
                export.CompletedUtc = DateTime.UtcNow;
                export.ExpiresUtc = export.CompletedUtc.Value + Retention;
                export.SizeBytes = new FileInfo(archive).Length;
                await WriteStatusAsync(export, CancellationToken.None).ConfigureAwait(false);
                _Logging.Info(_Header + "export " + export.Id + " of tenant " + export.TenantId + " completed (" + export.SizeBytes + " bytes)");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "export " + export.Id + " of tenant " + export.TenantId + " failed: " + ex.ToString());
                try { if (File.Exists(partial)) File.Delete(partial); } catch (IOException) { }
                export.Status = TenantExportStatusEnum.Failed;
                export.CompletedUtc = DateTime.UtcNow;
                export.Error = "The export could not be written. Try again, or contact support if it keeps failing.";
                try { await WriteStatusAsync(export, CancellationToken.None).ConfigureAwait(false); }
                catch (Exception writeEx) { _Logging.Warn(_Header + "recording the failure of export " + export.Id + " failed: " + writeEx.Message); }
            }
        }

        private static async Task AddAsync<T>(ZipArchive zip, TenantExportManifest manifest, string name, List<T> items)
        {
            ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
            using (Stream stream = entry.Open())
            {
                await JsonSerializer.SerializeAsync(stream, items, _Json).ConfigureAwait(false);
            }
            manifest.Files.Add(new TenantExportManifestFile { Name = name, Count = items.Count });
        }

        // The status as the owner sees it: expired past its time, and failed when no run of this Admiral will finish it.
        private async Task<TenantExport?> ReadCurrentAsync(string path, CancellationToken token)
        {
            TenantExport? export = await ReadStatusFileAsync(path, token).ConfigureAwait(false);
            if (export != null && IsUnfinished(export) && !_Running.ContainsKey(export.Id))
            {
                // The file may have been read while the run was still going, and the run ended since: it writes its last
                // status before it leaves the running set, so a second read sees how it ended.
                TenantExport? again = await ReadStatusFileAsync(path, token).ConfigureAwait(false);
                if (again != null) export = again;
                if (IsUnfinished(export) && !_Running.ContainsKey(export.Id))
                {
                    // An export left unfinished by a previous Admiral run.
                    export.Status = TenantExportStatusEnum.Failed;
                    export.Error = "The export was interrupted by a server restart. Start a new one.";
                }
            }

            if (export != null && export.Status == TenantExportStatusEnum.Completed && export.ExpiresUtc.HasValue && export.ExpiresUtc.Value <= DateTime.UtcNow)
                export.Status = TenantExportStatusEnum.Expired;
            return export;
        }

        private static bool IsUnfinished(TenantExport export)
        {
            return export.Status == TenantExportStatusEnum.Pending || export.Status == TenantExportStatusEnum.Running;
        }

        private async Task WriteStatusAsync(TenantExport export, CancellationToken token)
        {
            string folder = TenantFolder(export.TenantId);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, export.Id + ".json");
            await _StatusLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                string temp = path + ".tmp";
                await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(export, _Json), token).ConfigureAwait(false);
                await ReplaceAsync(temp, path, token).ConfigureAwait(false);
            }
            finally
            {
                _StatusLock.Release();
            }
        }

        // On Windows a file cannot be replaced while another process or thread has it open without delete sharing, so a
        // reader of the status (the owner polling the export, an indexer, a scanner) made the export fail. The service's own
        // reads share delete; a replace that still meets an open file tries again for a while.
        internal static async Task ReplaceAsync(string source, string destination, CancellationToken token)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    File.Move(source, destination, true);
                    return;
                }
                catch (Exception ex) when ((ex is IOException || ex is UnauthorizedAccessException) && attempt < _ReplaceAttempts)
                {
                    await Task.Delay(_ReplaceRetryDelay, token).ConfigureAwait(false);
                }
            }
        }

        internal static async Task<TenantExport?> ReadStatusFileAsync(string path, CancellationToken token)
        {
            try
            {
                string json;
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader reader = new StreamReader(stream))
                {
                    json = await reader.ReadToEndAsync(token).ConfigureAwait(false);
                }

                return JsonSerializer.Deserialize<TenantExport>(json);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                return null;
            }
        }

        private string TenantFolder(string tenantId)
        {
            if (!IsSafeId(tenantId)) throw new ArgumentException("Tenant id '" + tenantId + "' is not a safe folder name.", nameof(tenantId));
            return Path.Combine(ExportRoot, tenantId);
        }

        private static bool IsSafeId(string id)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 128) return false;
            foreach (char c in id)
            {
                if (!(Char.IsLetterOrDigit(c) || c == '_' || c == '-')) return false;
            }
            return true;
        }

        #endregion
    }
}
