namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;
    using Armada.Core;
    using ArmadaConstants = Armada.Core.Constants;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Settings;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Responses;

    /// <summary>
    /// Shared helper methods used by MCP tool registration classes.
    /// </summary>
    public static class McpToolHelpers
    {

        /// <summary>
        /// Page a query the way another one pages.
        /// </summary>
        /// <typeparam name="T">Query type.</typeparam>
        /// <param name="query">Query to page.</param>
        /// <param name="paging">Query that holds the caller's paging.</param>
        /// <returns>The query to page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static T Paged<T>(T query, PagedQuery paging) where T : PagedQuery
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            query.CopyPagingFrom(paging);
            return query;
        }

        private static readonly AsyncLocal<CancellationToken> _CallToken = new AsyncLocal<CancellationToken>();

        /// <summary>
        /// Cancellation token of the current MCP tool call (cancelled when the client cancels the call or the transport
        /// drops it), or <see cref="CancellationToken.None"/> outside an MCP call (in-process execution).
        /// </summary>
        public static CancellationToken CallToken
        {
            get { return _CallToken.Value; }
        }

        /// <summary>
        /// Set the current MCP tool call's token for this async flow. Call from inside the per-call async handler so the
        /// value never flows back to the transport.
        /// </summary>
        /// <param name="token">Token of the call.</param>
        public static void SetCallToken(CancellationToken token)
        {
            _CallToken.Value = token;
        }

        /// <summary>
        /// Checks whether a mission status transition is valid.
        /// </summary>
        /// <param name="current">Current mission status.</param>
        /// <param name="target">Target mission status.</param>
        /// <returns>True if the transition is allowed; otherwise, false.</returns>
        public static bool IsValidTransition(MissionStatusEnum current, MissionStatusEnum target)
        {
            return MissionStateMachine.IsValidTransition(current, target);
        }

        /// <summary>
        /// Describe every legal manual transition, derived from <see cref="MissionStateMachine.IsValidTransition"/>, for
        /// tool descriptions (for example "Pending->Assigned/Cancelled, ...").
        /// </summary>
        /// <returns>Comma-separated transition list.</returns>
        public static string DescribeMissionTransitions()
        {
            List<string> parts = new List<string>();
            foreach (MissionStatusEnum from in Enum.GetValues<MissionStatusEnum>())
            {
                List<string> targets = new List<string>();
                foreach (MissionStatusEnum to in Enum.GetValues<MissionStatusEnum>())
                {
                    if (MissionStateMachine.IsValidTransition(from, to)) targets.Add(to.ToString());
                }
                if (targets.Count > 0) parts.Add(from + "->" + String.Join("/", targets));
            }
            return String.Join(", ", parts);
        }

        /// <summary>
        /// The names of an enum's values joined with ", ", for tool descriptions that list accepted values.
        /// </summary>
        /// <typeparam name="TEnum">Enum type.</typeparam>
        /// <returns>Comma-separated value names in declaration order.</returns>
        public static string EnumNames<TEnum>() where TEnum : struct, Enum
        {
            return String.Join(", ", Enum.GetNames<TEnum>());
        }

        /// <summary>
        /// Resolve the auth context for the current MCP tool invocation. When the MCP transport
        /// authenticated the caller, Voltaic publishes the caller's tenant/user claims on the ambient
        /// <see cref="Voltaic.Core.RpcCallContext.Current"/> for this request's async flow; that identity is
        /// used so tools are scoped per-user exactly like the REST API. The transport refuses a call without a credential,
        /// so no identity means that a tool handler was called in process, which runs as the default tenant's admin.
        /// </summary>
        public static AuthContext ResolveCallerContext()
        {
            Voltaic.Core.RpcCallContext? caller = Voltaic.Core.RpcCallContext.Current;
            AuthContext? resolved = McpCallerClaims.Read(caller?.Claims, caller?.Principal);
            if (resolved != null) return resolved;

            return AuthContext.Authenticated(
                Constants.DefaultTenantId,
                Constants.DefaultUserId,
                false,
                true,
                "Mcp",
                null,
                "MCP Default Tenant");
        }

        private static string? Claim(IReadOnlyDictionary<string, string> claims, string name)
        {
            return claims.TryGetValue(name, out string? value) && !String.IsNullOrEmpty(value) ? value : null;
        }

        /// <summary>
        /// Add what a caller's run and credential are to its claims, where the caller has them.
        /// </summary>
        /// <param name="claims">Claims.</param>
        /// <param name="caller">Caller.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal static void AddRunClaims(IDictionary<string, string> claims, AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(claims);
            ArgumentNullException.ThrowIfNull(caller);
            if (!String.IsNullOrEmpty(caller.EmployeeId)) claims["employeeId"] = caller.EmployeeId;
            if (!String.IsNullOrEmpty(caller.RunTokenId)) claims["runTokenId"] = caller.RunTokenId;
            if (!String.IsNullOrEmpty(caller.TurnId)) claims["turnId"] = caller.TurnId;
            if (!String.IsNullOrEmpty(caller.LineageId)) claims["lineageId"] = caller.LineageId;
            if (!String.IsNullOrEmpty(caller.CredentialId)) claims["credentialId"] = caller.CredentialId;
            if (caller.CredentialKind.HasValue) claims["credentialKind"] = caller.CredentialKind.Value.ToString();
        }

        private static void ReadRunClaims(AuthContext caller, IReadOnlyDictionary<string, string> claims)
        {
            if (claims.TryGetValue("employeeId", out string? employeeId)) caller.EmployeeId = employeeId;
            if (claims.TryGetValue("runTokenId", out string? runTokenId)) caller.RunTokenId = runTokenId;
            if (claims.TryGetValue("turnId", out string? turnId)) caller.TurnId = turnId;
            if (claims.TryGetValue("lineageId", out string? lineageId)) caller.LineageId = lineageId;
            if (claims.TryGetValue("credentialId", out string? credentialId)) caller.CredentialId = credentialId;
            if (claims.TryGetValue("credentialKind", out string? kind) && Enum.TryParse(kind, out CredentialKindEnum parsed)) caller.CredentialKind = parsed;
        }

        /// <summary>
        /// Whether the current MCP call presented a credential that the transport authenticated (a bearer token or a
        /// session). False when a tool handler is called in process.
        /// </summary>
        /// <returns>True when the caller identity comes from a presented credential.</returns>
        public static bool HasPresentedCredential()
        {
            Voltaic.Core.RpcCallContext? caller = Voltaic.Core.RpcCallContext.Current;
            return caller != null
                && caller.Claims != null
                && caller.Claims.TryGetValue("userId", out string? userId)
                && !String.IsNullOrEmpty(userId);
        }

        /// <summary>
        /// Get record counts for all Armada tables.
        /// </summary>
        public static async Task<Dictionary<string, long>> GetRecordCountsAsync(string databasePath)
        {
            Dictionary<string, long> counts = new Dictionary<string, long>();
            string[] tables = new[] { "fleets", "vessels", "captains", "missions", "voyages", "docks", "events", "merge_entries" };

            string connStr = "Data Source=" + databasePath;
            using (SqliteConnection conn = new SqliteConnection(connStr))
            {
                await conn.OpenAsync().ConfigureAwait(false);

                foreach (string table in tables)
                {
                    using (SqliteCommand cmd = conn.CreateCommand())
                    {
                        // Verify table exists before counting
                        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name=@table;";
                        cmd.Parameters.AddWithValue("@table", table);
                        object? exists = await cmd.ExecuteScalarAsync().ConfigureAwait(false);
                        if (exists == null || exists == DBNull.Value)
                        {
                            counts[table] = 0;
                            continue;
                        }
                    }

                    using (SqliteCommand cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM " + table + ";";
                        object? result = await cmd.ExecuteScalarAsync().ConfigureAwait(false);
                        counts[table] = (result != null && result != DBNull.Value) ? Convert.ToInt64(result) : 0;
                    }
                }
            }

            return counts;
        }

        /// <summary>
        /// Read a text file safely, allowing concurrent writes from other processes.
        /// </summary>
        public static async Task<string> ReadTextFileSafeAsync(string path)
        {
            using FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using StreamReader reader = new StreamReader(fs);
            return await reader.ReadToEndAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Read a log file safely as lines, allowing concurrent writes from other processes.
        /// </summary>
        public static async Task<string[]> ReadLogFileSafeAsync(string path)
        {
            string content = await ReadTextFileSafeAsync(path).ConfigureAwait(false);
            return content.Split('\n');
        }

        /// <summary>
        /// Perform a backup of the database and settings into a ZIP file. SQLite only: the database is copied with the
        /// SQLite online backup API (a consistent snapshot that includes uncheckpointed WAL content) and zipped with
        /// settings.json and a manifest. The default destination is {DataDirectory}/backups.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="outputPath">ZIP path, or null for a timestamped file under {DataDirectory}/backups.</param>
        /// <returns>Path, timestamp, schema version, size, and record counts.</returns>
        /// <exception cref="NotSupportedException">When the database provider is not SQLite.</exception>
        public static async Task<object> PerformBackupAsync(DatabaseDriver database, ArmadaSettings settings, string? outputPath)
        {
            EnsureSqliteForBackup(settings);
            string databasePath = settings.Database.Filename;
            string backupsDir = Path.Combine(settings.DataDirectory, "backups");
            Directory.CreateDirectory(backupsDir);

            string timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd-HHmmss");
            string zipPath = outputPath ?? Path.Combine(backupsDir, "armada-backup-" + timestamp + ".zip");

            // Ensure parent directory exists
            string? zipDir = Path.GetDirectoryName(zipPath);
            if (!String.IsNullOrEmpty(zipDir)) Directory.CreateDirectory(zipDir);

            string tempDbPath = Path.Combine(Path.GetTempPath(), "armada-backup-" + Guid.NewGuid().ToString("N") + ".db");

            try
            {
                // Use SQLite online backup API for a consistent snapshot
                // Pooling=False ensures Windows releases the file handle when the connection is disposed,
                // so that ZipFile.Open can read the temp file without "used by another process" errors.
                string sourceConnStr = "Data Source=" + databasePath;
                string destConnStr = "Data Source=" + tempDbPath + ";Pooling=False";

                using (SqliteConnection sourceConn = new SqliteConnection(sourceConnStr))
                using (SqliteConnection destConn = new SqliteConnection(destConnStr))
                {
                    await sourceConn.OpenAsync().ConfigureAwait(false);
                    await destConn.OpenAsync().ConfigureAwait(false);
                    sourceConn.BackupDatabase(destConn);
                }

                int schemaVersion = await database.GetSchemaVersionAsync().ConfigureAwait(false);

                // Get record counts
                Dictionary<string, long> recordCounts = await GetRecordCountsAsync(databasePath).ConfigureAwait(false);

                // Black box: Database-target entries are in the copied database; external-target entries are listed
                // because their objects are not in the backup.
                Armada.Core.Models.BlackBoxBackupInventory blackBox = await Armada.Core.BlackBox.Storage.BlackBoxBackupInventoryBuilder.BuildAsync(database).ConfigureAwait(false);

                // Build manifest
                object manifest = new
                {
                    backupTimestampUtc = DateTime.UtcNow.ToString("o"),
                    schemaVersion = schemaVersion,
                    armadaVersion = ArmadaConstants.ProductVersion,
                    recordCounts = recordCounts,
                    blackBox = blackBox
                };

                string manifestJson = JsonSerializer.Serialize(manifest, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = true
                });

                // Create ZIP
                if (File.Exists(zipPath)) File.Delete(zipPath);

                using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                {
                    zip.CreateEntryFromFile(tempDbPath, "armada.db");

                    string settingsPath = settings.EffectiveSettingsFilePath;
                    if (File.Exists(settingsPath))
                    {
                        zip.CreateEntryFromFile(settingsPath, "settings.json");
                    }

                    ZipArchiveEntry manifestEntry = zip.CreateEntry("manifest.json");
                    using (StreamWriter writer = new StreamWriter(manifestEntry.Open()))
                    {
                        await writer.WriteAsync(manifestJson).ConfigureAwait(false);
                    }
                }

                long sizeBytes = new FileInfo(zipPath).Length;

                return new
                {
                    Path = zipPath,
                    TimestampUtc = DateTime.UtcNow.ToString("o"),
                    SchemaVersion = schemaVersion,
                    SizeBytes = sizeBytes,
                    RecordCounts = recordCounts,
                    BlackBox = new
                    {
                        blackBox.DatabaseEntries,
                        blackBox.ExternalEntries,
                        blackBox.ExternalTargets,
                        blackBox.Message
                    }
                };
            }
            finally
            {
                if (File.Exists(tempDbPath)) File.Delete(tempDbPath);
            }
        }

        /// <summary>
        /// Restore the database and settings from a ZIP backup file. SQLite only. A safety backup of the current state
        /// is written to {DataDirectory}/backups first; the backup's database is then copied into the live database
        /// with the SQLite online backup API (so open connections and the WAL stay consistent), and settings.json is
        /// replaced when the ZIP has one. Settings of a 1.x backup get their names of this release at once, through
        /// <see cref="SettingsNameMove"/>, which keeps the old file beside the new one. Restart the server afterward so every
        /// component reloads.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="filePath">Path of the ZIP to restore.</param>
        /// <param name="originalFilename">Name to report for the backup (for uploads).</param>
        /// <returns>Status, safety backup path, restored schema version, and a message.</returns>
        /// <exception cref="FileNotFoundException">When the ZIP does not exist.</exception>
        /// <exception cref="BackupValidationException">When the file is not a ZIP, has no armada.db, or is not an Armada database.</exception>
        /// <exception cref="NotSupportedException">When the database provider is not SQLite.</exception>
        public static async Task<BackupRestoreResult> PerformRestoreAsync(DatabaseDriver database, ArmadaSettings settings, string filePath, string? originalFilename = null)
        {
            EnsureSqliteForBackup(settings);
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Backup file not found: " + filePath);

            // Validate ZIP contents
            try
            {
                using (ZipArchive zip = ZipFile.OpenRead(filePath))
                {
                    ZipArchiveEntry? dbEntry = zip.GetEntry("armada.db");
                    if (dbEntry == null)
                        throw new BackupValidationException(BackupValidationFailureEnum.MissingDatabase, "ZIP does not contain armada.db entry");
                }
            }
            catch (InvalidDataException ex)
            {
                throw new BackupValidationException(BackupValidationFailureEnum.NotAZipArchive, "The file is not a valid ZIP archive", ex);
            }

            string tempDir = Path.Combine(Path.GetTempPath(), "armada-restore-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            try
            {
                // Extract ZIP
                ZipFile.ExtractToDirectory(filePath, tempDir);

                string extractedDbPath = Path.Combine(tempDir, "armada.db");
                string extractedSettingsPath = Path.Combine(tempDir, "settings.json");

                // Validate extracted database
                string validateConnStr = "Data Source=" + extractedDbPath + ";Pooling=False";
                object? migrationsTable;
                int backupSchemaVersion = 0;
                try
                {
                    using (SqliteConnection validateConn = new SqliteConnection(validateConnStr))
                    {
                        await validateConn.OpenAsync().ConfigureAwait(false);
                        using (SqliteCommand cmd = validateConn.CreateCommand())
                        {
                            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='schema_migrations';";
                            migrationsTable = await cmd.ExecuteScalarAsync().ConfigureAwait(false);
                        }
                        if (migrationsTable != null && migrationsTable != DBNull.Value)
                        {
                            using (SqliteCommand cmd = validateConn.CreateCommand())
                            {
                                cmd.CommandText = "SELECT COALESCE(MAX(version), 0) FROM schema_migrations;";
                                backupSchemaVersion = Convert.ToInt32(await cmd.ExecuteScalarAsync().ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture);
                            }
                        }
                    }
                }
                catch (SqliteException ex)
                {
                    throw new BackupValidationException(BackupValidationFailureEnum.NotAnArmadaDatabase, "The backup's armada.db is not a SQLite database", ex);
                }
                if (migrationsTable == null || migrationsTable == DBNull.Value)
                    throw new BackupValidationException(BackupValidationFailureEnum.NotAnArmadaDatabase, "Extracted database does not contain schema_migrations table; not a valid Armada backup");
                if (MinimumUpgradeSource.IsTooOld(backupSchemaVersion))
                    throw new BackupValidationException(BackupValidationFailureEnum.ReleaseTooOld, "The backup is at schema version " + backupSchemaVersion
                        + ", from a release older than " + MinimumUpgradeSource.Release + ", which this release cannot upgrade. Restore it on Armada " + MinimumUpgradeSource.Release
                        + ", start that release once so it upgrades the database, and back it up again. Nothing was changed.");

                // Create safety backup of current state
                string timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd-HHmmss");
                string backupsDir = Path.Combine(settings.DataDirectory, "backups");
                Directory.CreateDirectory(backupsDir);
                string safetyBackupPath = Path.Combine(backupsDir, "pre-restore-" + timestamp + ".zip");

                await PerformBackupAsync(database, settings, safetyBackupPath).ConfigureAwait(false);

                // Copy the backup into the live database page by page. Unlike overwriting the file, the online backup
                // API takes the database lock, writes through the live WAL, and leaves connections other components
                // hold open pointing at a consistent database. The live database's write gate is held throughout so
                // the restore queues with the server's own writers instead of contending with them.
                string liveConnStr = "Data Source=" + settings.Database.Filename;
                using (SqliteWriteLease writeLease = await SqliteWriteGate.ForConnectionString(liveConnStr).EnterAsync().ConfigureAwait(false))
                using (SqliteConnection source = new SqliteConnection(validateConnStr))
                using (SqliteConnection live = new SqliteProviderConnection(liveConnStr))
                {
                    await source.OpenAsync().ConfigureAwait(false);
                    await live.OpenAsync().ConfigureAwait(false);
                    source.BackupDatabase(live);
                    using (SqliteCommand checkpoint = live.CreateCommand())
                    {
                        checkpoint.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
                        await checkpoint.ExecuteNonQueryAsync().ConfigureAwait(false);
                    }
                }

                // Replace settings.json if present in backup
                bool settingsRestored = false;
                bool settingsReadable = true;
                if (File.Exists(extractedSettingsPath))
                {
                    string settingsPath = settings.EffectiveSettingsFilePath;
                    File.Copy(extractedSettingsPath, settingsPath, overwrite: true);
                    settingsRestored = true;

                    // The database is already restored here, so a settings file that is not JSON is reported and not thrown.
                    try { await SettingsNameMove.MoveFileAsync(settingsPath, await File.ReadAllTextAsync(settingsPath).ConfigureAwait(false)).ConfigureAwait(false); }
                    catch (JsonException) { settingsReadable = false; }
                }

                int schemaVersion = await database.GetSchemaVersionAsync().ConfigureAwait(false);

                // Report which restored black box entries point at objects outside the database.
                Armada.Core.Models.BlackBoxBackupInventory blackBox = await Armada.Core.BlackBox.Storage.BlackBoxBackupInventoryBuilder.BuildAsync(database, 100).ConfigureAwait(false);

                string displayName = !String.IsNullOrEmpty(originalFilename) ? originalFilename : Path.GetFileName(filePath);
                string message = "Database restored from " + displayName + ". ";
                if (!settingsRestored)
                    message += "Warning: settings.json was not found in the backup ZIP. ";
                else if (!settingsReadable)
                    message += "Warning: the restored settings.json is not valid JSON. Correct it before you restart the server. ";
                if (blackBox.ExternalEntries > 0) message += blackBox.Message + " ";
                message += "Restart the server to reload the restored data.";

                return new BackupRestoreResult
                {
                    Status = "restored",
                    BackupPath = safetyBackupPath,
                    SchemaVersion = schemaVersion,
                    Message = message,
                    BlackBox = new BackupRestoreBlackBox
                    {
                        DatabaseEntries = blackBox.DatabaseEntries,
                        ExternalEntries = blackBox.ExternalEntries,
                        ExternalTargets = blackBox.ExternalTargets,
                        ExternalEntryIds = blackBox.ExternalEntryRefs.Select(r => r.EntryId).ToList(),
                        ExternalEntryIdsTruncated = blackBox.ExternalEntryRefsTruncated,
                        Message = blackBox.Message
                    }
                };
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    try { Directory.Delete(tempDir, recursive: true); }
                    catch { /* best effort cleanup */ }
                }
            }
        }

        private static void EnsureSqliteForBackup(ArmadaSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.Database.Type != DatabaseTypeEnum.Sqlite)
            {
                throw new NotSupportedException("Built-in backup and restore support SQLite only. Back up " + settings.Database.Type +
                    " with its own tools (pg_dump); see docs/UPGRADING.md.");
            }
        }
    }
}
