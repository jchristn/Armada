namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;

    /// <summary>
    /// The one backup the upgrade to 2.0 takes of a SQLite database (AG-1.6). It is taken with the online backup while this
    /// process holds the database exclusively, checked with <c>PRAGMA integrity_check</c>, and kept in a folder whose name
    /// and record set it apart from the backups that are pruned, also by an older Armada. A run that resumes uses the
    /// backup of the run that was interrupted. Not thread safe; used once per startup.
    /// </summary>
    internal sealed class SqliteUpgradeBackup
    {
        #region Public-Members

        /// <summary>
        /// Name prefix of the kept backup folders. It differs from <see cref="MigrationBackupService.BackupFolderPrefix"/>,
        /// which every Armada version prunes.
        /// </summary>
        internal const string FolderPrefix = "upgrade-2.0-";

        /// <summary>
        /// File name of the <see cref="UpgradeBackupRecord"/>. A folder without it is an attempt that did not finish.
        /// </summary>
        internal const string RecordFileName = "upgrade-backup.json";

        #endregion

        #region Private-Members

        private const string _PartialSuffix = ".partial";
        private const int _SqliteBusy = 5;
        private const int _SqliteLocked = 6;
        private const int _HashBufferBytes = 1024 * 1024;

        // Header fields of a SQLite file that change although no content did: journal mode (18, 19), change counter (24 to
        // 27), schema cookie (40 to 43), version-valid-for (92 to 95) and the library version (96 to 99).
        private static readonly int[] _VolatileHeaderBytes = new[] { 18, 19, 24, 25, 26, 27, 40, 41, 42, 43, 92, 93, 94, 95, 96, 97, 98, 99 };
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { WriteIndented = true };

        private readonly string _DatabasePath;
        private readonly string _Root;
        private readonly Func<DateTime> _Clock;
        private readonly int _LockWaitSeconds;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="databasePath">Full path of the database.</param>
        /// <param name="root">Folder that holds the backups.</param>
        /// <param name="clock">UTC clock.</param>
        /// <param name="lockWaitSeconds">How long to wait for another process to let go of the database.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        internal SqliteUpgradeBackup(string databasePath, string root, Func<DateTime> clock, int lockWaitSeconds)
        {
            if (string.IsNullOrEmpty(databasePath)) throw new ArgumentNullException(nameof(databasePath));
            if (string.IsNullOrEmpty(root)) throw new ArgumentNullException(nameof(root));
            _DatabasePath = databasePath;
            _Root = root;
            _Clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _LockWaitSeconds = lockWaitSeconds;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Folder of the newest kept backup of this database whose upgrade has not finished, or null.
        /// </summary>
        /// <returns>The folder, or null.</returns>
        internal string? FindUnfinished()
        {
            return Folders()
                .Where(folder => IsUnfinished(ReadRecord(folder)))
                .OrderByDescending(folder => Path.GetFileName(folder), StringComparer.Ordinal)
                .FirstOrDefault();
        }

        /// <summary>
        /// Record that the upgrade finished, so that a later one takes its own backup.
        /// </summary>
        internal void MarkFinished()
        {
            foreach (string folder in Folders())
            {
                UpgradeBackupRecord? record = ReadRecord(folder);
                if (!IsUnfinished(record)) continue;
                record!.CompletedUtc = _Clock().ToUniversalTime();
                WriteRecord(folder, record);
            }
        }

        /// <summary>
        /// Take the backup, or return the one an interrupted run of the same upgrade took.
        /// </summary>
        /// <param name="currentVersion">Schema version in the database.</param>
        /// <param name="targetVersion">Schema version the upgrade goes to.</param>
        /// <param name="firstNewVersion">First schema version of 2.0. From there on only the earlier backup holds the old data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The folder and whether an earlier run took it.</returns>
        /// <exception cref="MigrationStoppedException">Another process holds the database, or the copy is damaged.</exception>
        /// <exception cref="IOException">The copy could not be written.</exception>
        internal async Task<SqliteUpgradeBackupOutcome> TakeAsync(int currentVersion, int targetVersion, int firstNewVersion, CancellationToken token = default)
        {
            SqliteConnection.ClearAllPools();
            using (SqliteConnection source = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = _DatabasePath, Mode = SqliteOpenMode.ReadWrite, Pooling = false, DefaultTimeout = _LockWaitSeconds }.ConnectionString))
            {
                await HoldExclusivelyAsync(source, token).ConfigureAwait(false);

                // Once a 2.0 migration is recorded, only the backup of the interrupted run still holds the old data.
                string? earlier = FindUnfinished();
                if (earlier != null && currentVersion >= firstNewVersion && await IsUsableAsync(earlier, token).ConfigureAwait(false))
                    return new SqliteUpgradeBackupOutcome(earlier, true);

                string folder = NewFolder(currentVersion, targetVersion);
                string partial = folder + _PartialSuffix;
                try
                {
                    UpgradeBackupRecord record = await CopyAsync(source, partial, currentVersion, targetVersion, token).ConfigureAwait(false);

                    // Before that, the old version can have been used since the interrupted run. Its backup serves again only
                    // when the database still has the same content.
                    if (earlier != null && currentVersion < firstNewVersion && ReadRecord(earlier)!.ContentSha256 == record.ContentSha256
                        && await IsUsableAsync(earlier, token).ConfigureAwait(false))
                    {
                        Directory.Delete(partial, true);
                        return new SqliteUpgradeBackupOutcome(earlier, true);
                    }

                    WriteRecord(partial, record);
                    Directory.Move(partial, folder);
                    return new SqliteUpgradeBackupOutcome(folder, false);
                }
                catch
                {
                    try { if (Directory.Exists(partial)) Directory.Delete(partial, true); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
                    throw;
                }
            }
        }

        #endregion

        #region Private-Methods

        private async Task HoldExclusivelyAsync(SqliteConnection connection, CancellationToken token)
        {
            try
            {
                await connection.OpenAsync(token).ConfigureAwait(false);

                // A connection in WAL mode keeps a shared lock on the file for as long as it is open, also when idle. Leaving
                // WAL mode needs that file alone, so it fails while any other process has the database open, and it moves
                // the write-ahead log into the file first. The exclusive locking mode then keeps every other process out
                // until this connection closes. The driver turns WAL mode on again when it migrates.
                await ScalarAsync(connection, "PRAGMA locking_mode=EXCLUSIVE;", token).ConfigureAwait(false);
                string mode = await ScalarAsync(connection, "PRAGMA journal_mode=DELETE;", token).ConfigureAwait(false);
                if (!string.Equals(mode, "delete", StringComparison.OrdinalIgnoreCase)) throw InUse(null);
                await ScalarAsync(connection, "BEGIN EXCLUSIVE; COMMIT;", token).ConfigureAwait(false);
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == _SqliteBusy || ex.SqliteErrorCode == _SqliteLocked)
            {
                throw InUse(ex);
            }
        }

        private MigrationStoppedException InUse(Exception? cause)
        {
            return new MigrationStoppedException("Another process has the database " + _DatabasePath + " open, so the upgrade to 2.0 did not start and nothing was changed. "
                + "Stop every other Armada that uses it (an Admiral, an 'armada mcp stdio' of 1.x that an MCP client started, a database browser), then start Armada again. See docs/UPGRADING.md.", cause);
        }

        private static async Task<bool> IsUsableAsync(string folder, CancellationToken token)
        {
            UpgradeBackupRecord record = ReadRecord(folder)!;
            string copy = Path.Combine(folder, record.BackupFile);
            return File.Exists(copy) && await HashAsync(copy, token).ConfigureAwait(false) == record.ContentSha256;
        }

        private string NewFolder(int currentVersion, int targetVersion)
        {
            Directory.CreateDirectory(_Root);
            foreach (string abandoned in Directory.GetDirectories(_Root, FolderPrefix + "*" + _PartialSuffix)) Directory.Delete(abandoned, true);
            string stamp = _Clock().ToUniversalTime().ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture);
            string name = FolderPrefix + stamp + "-v" + currentVersion + "-to-v" + targetVersion;
            string folder = Path.Combine(_Root, name);
            for (int i = 1; Directory.Exists(folder); i++) folder = Path.Combine(_Root, name + "-" + i.ToString(CultureInfo.InvariantCulture));
            return folder;
        }

        private async Task<UpgradeBackupRecord> CopyAsync(SqliteConnection source, string folder, int currentVersion, int targetVersion, CancellationToken token)
        {
            Directory.CreateDirectory(folder);
            string copy = Path.Combine(folder, Path.GetFileName(_DatabasePath));
            CreatePrivateFile(copy);
            using (SqliteConnection destination = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = copy, Pooling = false }.ConnectionString))
            {
                await destination.OpenAsync(token).ConfigureAwait(false);
                source.BackupDatabase(destination);
            }

            await CheckAsync(copy, currentVersion, token).ConfigureAwait(false);
            return new UpgradeBackupRecord
            {
                DatabasePath = _DatabasePath,
                BackupFile = Path.GetFileName(copy),
                FromVersion = currentVersion,
                TargetVersion = targetVersion,
                ContentSha256 = await HashAsync(copy, token).ConfigureAwait(false),
                CreatedUtc = _Clock().ToUniversalTime()
            };
        }

        private async Task CheckAsync(string copy, int expectedVersion, CancellationToken token)
        {
            string result;
            try
            {
                using (SqliteConnection connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = copy, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ConnectionString))
                {
                    await connection.OpenAsync(token).ConfigureAwait(false);
                    result = await ScalarAsync(connection, "PRAGMA integrity_check(1);", token).ConfigureAwait(false);
                    if (result == "ok")
                    {
                        string version = await ScalarAsync(connection, "SELECT COALESCE(MAX(version), 0) FROM schema_migrations;", token).ConfigureAwait(false);
                        if (version != expectedVersion.ToString(CultureInfo.InvariantCulture)) result = "schema version " + version + " where " + expectedVersion + " was expected";
                    }
                }
            }
            catch (SqliteException ex)
            {
                throw Damaged(ex.Message, ex);
            }

            if (result != "ok") throw Damaged(result, null);
        }

        private MigrationStoppedException Damaged(string finding, Exception? cause)
        {
            return new MigrationStoppedException("The backup of " + _DatabasePath + " did not pass its integrity check (" + finding + "), so the upgrade to 2.0 did not start and nothing was changed. "
                + "The database itself is probably damaged: repair it, or restore an earlier backup, then start Armada again. See docs/UPGRADING.md.", cause);
        }

        private void CreatePrivateFile(string path)
        {
            // The copy holds tokens and keys, so it gets the permissions of the database and not the default ones.
            File.Create(path).Dispose();
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, File.GetUnixFileMode(_DatabasePath));
        }

        private bool IsUnfinished(UpgradeBackupRecord? record)
        {
            return record != null && record.CompletedUtc == null && string.Equals(record.DatabasePath, _DatabasePath, StringComparison.Ordinal);
        }

        private List<string> Folders()
        {
            return Directory.Exists(_Root) ? Directory.GetDirectories(_Root, FolderPrefix + "*").ToList() : new List<string>();
        }

        private static UpgradeBackupRecord? ReadRecord(string folder)
        {
            string path = Path.Combine(folder, RecordFileName);
            if (folder.EndsWith(_PartialSuffix, StringComparison.Ordinal) || !File.Exists(path)) return null;
            try
            {
                return JsonSerializer.Deserialize<UpgradeBackupRecord>(File.ReadAllText(path));
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static void WriteRecord(string folder, UpgradeBackupRecord record)
        {
            string path = Path.Combine(folder, RecordFileName);
            File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(record, _Json));
            File.Move(path + ".tmp", path, true);
        }

        private static async Task<string> ScalarAsync(SqliteConnection connection, string sql, CancellationToken token)
        {
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;
                object? value = await command.ExecuteScalarAsync(token).ConfigureAwait(false);
                return Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
            }
        }

        private static async Task<string> HashAsync(string path, CancellationToken token)
        {
            // Only ever a copy: on Unix, closing any handle of a file drops every lock this process has on it, so reading the
            // live database like this would let go of the exclusive lock.
            using (IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1, true))
            {
                byte[] buffer = new byte[_HashBufferBytes];
                bool first = true;
                int read;
                while ((read = await stream.ReadAtLeastAsync(buffer, buffer.Length, false, token).ConfigureAwait(false)) > 0)
                {
                    if (first)
                    {
                        foreach (int offset in _VolatileHeaderBytes.Where(offset => offset < read)) buffer[offset] = 0;
                        first = false;
                    }

                    hash.AppendData(buffer, 0, read);
                }

                return Convert.ToHexString(hash.GetHashAndReset());
            }
        }

        #endregion
    }
}
