namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Settings;

    /// <summary>
    /// Protects data before startup applies schema migrations (V1 readiness W3.2). Call
    /// <see cref="PrepareAsync"/> after creating the database driver and before
    /// <see cref="DatabaseDriver.InitializeAsync"/>. When migrations are pending on an existing database:
    /// for SQLite the database file and its -wal/-shm siblings are copied to a timestamped folder under
    /// <c>{DataDirectory}/backups</c> and the oldest pre-migration backups beyond
    /// <see cref="DatabaseSettings.MigrationBackupRetentionCount"/> are deleted; for PostgreSQL a prominent warning with the provider's dump command is logged and, when
    /// <see cref="DatabaseSettings.RequireBackupConfirmationForMigrations"/> is true and no confirmation covers the
    /// target version, startup is refused with <see cref="MigrationBackupRequiredException"/>.
    /// <para>
    /// The upgrade to 2.0 has stricter rules (AG-1.6), because it drops what it has moved. A database is in that upgrade
    /// when it is not empty and not newer than this build, and one of these holds:
    /// </para>
    /// <list type="bullet">
    /// <item><description>its schema version is <see cref="LastSchemaVersionBefore20"/> or lower and this build goes
    /// higher;</description></item>
    /// <item><description>something on the declared removal list still exists in it, so the closing phase has not
    /// run;</description></item>
    /// <item><description>on SQLite, an earlier run took its backup and was interrupted between two 2.0
    /// migrations.</description></item>
    /// </list>
    /// <para>
    /// SQLite then gets one backup through the online backup, checked for integrity, never pruned and not taken again when
    /// a run resumes, and the upgrade stops with <see cref="MigrationStoppedException"/> while another process holds the
    /// database. PostgreSQL refuses to start until a backup is confirmed for exactly the target version, whatever
    /// <see cref="DatabaseSettings.RequireBackupConfirmationForMigrations"/> says.
    /// </para>
    /// Not thread-safe; call once per startup.
    /// </summary>
    public class MigrationBackupService
    {
        #region Public-Members

        /// <summary>
        /// Environment variable an operator can set to the target schema version to confirm a server-provider
        /// backup was taken (an alternative to <see cref="DatabaseSettings.ConfirmedBackupForSchemaVersion"/>).
        /// </summary>
        public const string ConfirmBackupEnvVar = "ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION";

        /// <summary>
        /// Name prefix of the folders holding automatic pre-migration SQLite backups.
        /// </summary>
        public const string BackupFolderPrefix = "pre-migration-";

        /// <summary>
        /// Last schema version before 2.0. A database at or below it has not started the upgrade to 2.0.
        /// </summary>
        public const int LastSchemaVersionBefore20 = 155;

        /// <summary>
        /// Seconds the upgrade to 2.0 waits for another process to close the SQLite database before it stops. Default 10,
        /// minimum 1, maximum 300; out-of-range values are clamped.
        /// </summary>
        public int DatabaseInUseWaitSeconds
        {
            get => _DatabaseInUseWaitSeconds;
            set => _DatabaseInUseWaitSeconds = Math.Clamp(value, 1, 300);
        }

        #endregion

        #region Private-Members

        private string _Header = "[MigrationBackupService] ";
        private int _DatabaseInUseWaitSeconds = 10;
        private ArmadaSettings _Settings;
        private LoggingModule _Logging;
        private Func<DateTime> _Clock;
        private Func<string, string?> _ReadEnvironment;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Application settings (database settings and data directory).</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="clock">UTC clock used to name backups; defaults to <see cref="DateTime.UtcNow"/>.</param>
        /// <param name="readEnvironment">Environment reader; defaults to <see cref="Environment.GetEnvironmentVariable(string)"/>.</param>
        /// <exception cref="ArgumentNullException">When settings or logging is null.</exception>
        public MigrationBackupService(ArmadaSettings settings, LoggingModule logging, Func<DateTime>? clock = null, Func<string, string?>? readEnvironment = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Clock = clock ?? (() => DateTime.UtcNow);
            _ReadEnvironment = readEnvironment ?? Environment.GetEnvironmentVariable;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Protect the database, migrate it, and record that the upgrade finished: <see cref="PrepareAsync"/>,
        /// <see cref="DatabaseDriver.InitializeAsync"/>, then <see cref="CompleteAsync"/>. Every process that opens
        /// the configured database calls this instead of initializing the driver itself.
        /// </summary>
        /// <param name="driver">Driver for the configured database (not yet initialized).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was found and done.</returns>
        /// <exception cref="ArgumentNullException">When driver is null.</exception>
        /// <exception cref="MigrationBackupRequiredException">When a server provider needs a confirmed backup.</exception>
        /// <exception cref="MigrationStoppedException">When the upgrade to 2.0 could not take its SQLite backup.</exception>
        /// <exception cref="SchemaVerificationException">When moved data does not match its source; nothing was dropped.</exception>
        /// <exception cref="IOException">When the SQLite backup copy fails.</exception>
        public async Task<MigrationBackupResult> MigrateAsync(DatabaseDriver driver, CancellationToken token = default)
        {
            MigrationBackupResult result = await PrepareAsync(driver, token).ConfigureAwait(false);
            driver.Secrets ??= new SecretProtector(MasterKeyProvider.ForSettings(_Settings));
            UpgradeReportRecorder recorder = new UpgradeReportRecorder(_Settings, _Logging, _Clock);
            List<string> pending = (await driver.GetPendingRemovalsAsync(token).ConfigureAwait(false)).Select(r => r.Label).ToList();
            try
            {
                await driver.InitializeAsync(token).ConfigureAwait(false);
            }
            catch (SchemaVerificationException ex)
            {
                await recorder.FailAsync(driver, result, ex, token).ConfigureAwait(false);
                throw;
            }

            await CompleteAsync(driver, token).ConfigureAwait(false);
            await recorder.CompleteAsync(driver, result, pending, token).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// Record on the kept SQLite backup that the upgrade it protects finished, so that a later upgrade is not taken for
        /// the same one resuming. Does nothing while a migration or a removal is pending. The backup itself stays.
        /// </summary>
        /// <param name="driver">Driver for the configured database, after <see cref="DatabaseDriver.InitializeAsync"/>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">When driver is null.</exception>
        public async Task CompleteAsync(DatabaseDriver driver, CancellationToken token = default)
        {
            if (driver == null) throw new ArgumentNullException(nameof(driver));
            if (_Settings.Database.Type != DatabaseTypeEnum.Sqlite) return;
            SqliteUpgradeBackup kept = UpgradeBackup();
            if (kept.FindUnfinished() == null) return;
            if (await driver.GetPendingMigrationCountAsync(token).ConfigureAwait(false) > 0) return;
            if ((await driver.GetPendingRemovalsAsync(token).ConfigureAwait(false)).Count > 0) return;
            kept.MarkFinished();
        }

        /// <summary>
        /// Inspect the database and, when migrations are pending, back it up (SQLite) or warn and optionally refuse
        /// (server providers). Must run before <see cref="DatabaseDriver.InitializeAsync"/>.
        /// </summary>
        /// <param name="driver">Driver for the configured database (not yet initialized).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was found and done.</returns>
        /// <exception cref="ArgumentNullException">When driver is null.</exception>
        /// <exception cref="MigrationBackupRequiredException">When a server provider requires a confirmed backup and none covers the target version.</exception>
        /// <exception cref="MigrationStoppedException">When the upgrade to 2.0 finds another process holding the SQLite
        /// database, or its backup does not pass the integrity check.</exception>
        /// <exception cref="IOException">When the SQLite backup copy fails; startup must not migrate without it.</exception>
        public async Task<MigrationBackupResult> PrepareAsync(DatabaseDriver driver, CancellationToken token = default)
        {
            if (driver == null) throw new ArgumentNullException(nameof(driver));

            DatabaseSettings db = _Settings.Database;
            int target = driver.GetLatestSchemaVersion();

            if (db.Type == DatabaseTypeEnum.Sqlite)
            {
                string path = SqlitePath();
                if (!File.Exists(path))
                {
                    return new MigrationBackupResult { Provider = db.Type, TargetVersion = target };
                }
            }

            int current = await driver.GetSchemaVersionAsync(token).ConfigureAwait(false);
            bool removalsPending = (await driver.GetPendingRemovalsAsync(token).ConfigureAwait(false)).Count > 0;
            bool upgrade = current > 0 && current <= target && (removalsPending || (current <= LastSchemaVersionBefore20 && target > LastSchemaVersionBefore20));
            UpgradeCheckReport? check = upgrade ? await CheckUpgradeAsync(driver, token).ConfigureAwait(false) : null;
            MigrationBackupResult result = await PrepareForVersionsAsync(current, target, removalsPending, token).ConfigureAwait(false);
            result.UpgradeCheck = check;
            return result;
        }

        /// <summary>
        /// Apply the pre-migration policy for known schema versions with no removal pending.
        /// </summary>
        /// <param name="currentVersion">Schema version in the database (0 when empty).</param>
        /// <param name="targetVersion">Schema version this build migrates to.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was found and done.</returns>
        /// <exception cref="MigrationBackupRequiredException">When a server provider requires a confirmed backup and none covers the target version.</exception>
        /// <exception cref="MigrationStoppedException">When the upgrade to 2.0 could not take its SQLite backup.</exception>
        public Task<MigrationBackupResult> PrepareForVersionsAsync(int currentVersion, int targetVersion, CancellationToken token = default)
        {
            return PrepareForVersionsAsync(currentVersion, targetVersion, false, token);
        }

        /// <summary>
        /// Apply the pre-migration policy for known schema versions. <see cref="PrepareAsync"/> calls this after
        /// reading the versions; it is public so the policy can be exercised without a live server database.
        /// </summary>
        /// <param name="currentVersion">Schema version in the database (0 when empty).</param>
        /// <param name="targetVersion">Schema version this build migrates to.</param>
        /// <param name="removalsPending">Whether something on the declared removal list still exists in the database.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was found and done.</returns>
        /// <exception cref="MigrationBackupRequiredException">When a server provider requires a confirmed backup and none covers the target version.</exception>
        /// <exception cref="MigrationStoppedException">When the upgrade to 2.0 could not take its SQLite backup.</exception>
        public async Task<MigrationBackupResult> PrepareForVersionsAsync(int currentVersion, int targetVersion, bool removalsPending, CancellationToken token = default)
        {
            DatabaseSettings db = _Settings.Database;
            MigrationBackupResult result = new MigrationBackupResult
            {
                Provider = db.Type,
                CurrentVersion = currentVersion,
                TargetVersion = targetVersion
            };

            if (currentVersion > targetVersion)
            {
                _Logging.Warn(_Header + "database schema v" + currentVersion + " is newer than this build (v" + targetVersion + "); " +
                    "running an older Armada against a newer database is not supported. Restore a backup taken before the upgrade or run the newer build.");
                return result;
            }

            // A new, empty database has nothing to protect; an up-to-date one has nothing to migrate or drop.
            if (currentVersion <= 0 || (currentVersion == targetVersion && !removalsPending)) return result;

            result.MigrationsPending = true;
            result.IsUpgradeTo20 = removalsPending
                || (currentVersion <= LastSchemaVersionBefore20 && targetVersion > LastSchemaVersionBefore20)
                || (db.Type == DatabaseTypeEnum.Sqlite && UpgradeBackup().FindUnfinished() != null);
            token.ThrowIfCancellationRequested();

            if (db.Type != DatabaseTypeEnum.Sqlite) CheckServerProvider(result);
            else if (result.IsUpgradeTo20) await BackupForUpgradeTo20Async(result, token).ConfigureAwait(false);
            else BackupSqlite(result);

            return result;
        }

        /// <summary>
        /// Build the command an operator runs to dump the configured server database before an upgrade.
        /// </summary>
        /// <param name="db">Database settings.</param>
        /// <param name="targetVersion">Target schema version, used in the dump file name.</param>
        /// <returns>The dump command, or null for SQLite.</returns>
        public static string? BuildDumpCommand(DatabaseSettings db, int targetVersion)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            string file = "armada-before-schema-v" + targetVersion.ToString(CultureInfo.InvariantCulture);
            switch (db.Type)
            {
                case DatabaseTypeEnum.Postgresql:
                    return "pg_dump -h " + db.Hostname + " -p " + (db.Port > 0 ? db.Port : 5432) + " -U " + db.Username +
                        " -Fc -f " + file + ".dump " + db.DatabaseName;
                default:
                    return null;
            }
        }

        /// <summary>
        /// List the automatic pre-migration backup folders under the data directory, newest first.
        /// </summary>
        /// <returns>Absolute folder paths, newest first.</returns>
        public List<string> ListBackups()
        {
            string root = BackupRoot();
            if (!Directory.Exists(root)) return new List<string>();
            return Directory.GetDirectories(root, BackupFolderPrefix + "*")
                .OrderByDescending(d => Path.GetFileName(d), StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// Whether a backup is confirmed for exactly one schema version, as the upgrade to 2.0 needs on a server database.
        /// </summary>
        /// <param name="db">Database settings.</param>
        /// <param name="readEnvironment">Environment reader.</param>
        /// <param name="targetVersion">Schema version.</param>
        /// <returns>True when the setting or the environment variable names it.</returns>
        internal static bool ConfirmsExactly(DatabaseSettings db, Func<string, string?> readEnvironment, int targetVersion)
        {
            return db.ConfirmedBackupForSchemaVersion == targetVersion || ConfirmedInEnvironment(readEnvironment) == targetVersion;
        }

        #endregion

        #region Private-Methods

        private async Task<UpgradeCheckReport?> CheckUpgradeAsync(DatabaseDriver driver, CancellationToken token)
        {
            UpgradeCheckReport check;
            try
            {
                check = await new UpgradeCheckService(_Settings, _ReadEnvironment).CheckAsync(driver, token).ConfigureAwait(false);
            }
            catch (DbException ex)
            {
                // A damaged or busy database is for the backup to report: it says what to do about it.
                _Logging.Warn(_Header + "the upgrade check could not read the database: " + ex.Message);
                return null;
            }

            foreach (UpgradeFinding finding in check.Findings)
                _Logging.Warn(_Header + "upgrade check, " + finding.Severity + (finding.Subject.Length > 0 ? ", " + finding.Subject : "") + ": " + finding.Message);

            // The backup has its own refusal, which prints the dump command. A database that is too old or too new never gets here.
            List<UpgradeFinding> blockers = check.Blockers().Where(f => f.Kind != UpgradeFindingKindEnum.Backup && f.Subject != UpgradeCheckService.SchemaVersionSubject).ToList();
            if (blockers.Count > 0)
                throw new MigrationStoppedException("The upgrade to 2.0 did not start and changed nothing. " + String.Join(" ", blockers.Select(b => b.Message)));
            return check;
        }

        private string SqlitePath()
        {
            string filename = _Settings.Database.Filename;
            if (Path.IsPathRooted(filename)) return Path.GetFullPath(filename);
            return Path.GetFullPath(Path.Combine(_Settings.DataDirectory, filename));
        }

        private string BackupRoot()
        {
            return Path.Combine(_Settings.DataDirectory, "backups");
        }

        private SqliteUpgradeBackup UpgradeBackup()
        {
            return new SqliteUpgradeBackup(SqlitePath(), BackupRoot(), _Clock, _DatabaseInUseWaitSeconds);
        }

        private async Task BackupForUpgradeTo20Async(MigrationBackupResult result, CancellationToken token)
        {
            SqliteUpgradeBackupOutcome outcome = await UpgradeBackup().TakeAsync(result.CurrentVersion, result.TargetVersion, LastSchemaVersionBefore20 + 1, token).ConfigureAwait(false);
            result.BackupDirectory = outcome.Folder;
            result.BackupResumed = outcome.Resumed;
            _Logging.Warn(_Header + "upgrading to 2.0 (schema v" + result.CurrentVersion + " -> v" + result.TargetVersion + "). " +
                (outcome.Resumed ? "An earlier run was interrupted; its backup is " : "Took and checked a backup: ") + outcome.Folder + ". " +
                "Going back means restoring it: stop Armada, delete " + SqlitePath() + " with its -wal and -shm files, copy the database file from that folder in its place, and start the previous version. " +
                "Armada never deletes this backup. It holds the tokens and keys of the old version.");
        }

        private void BackupSqlite(MigrationBackupResult result)
        {
            string source = SqlitePath();

            // Release pooled handles so the copy sees a quiescent file set (nothing else has the database open
            // before migrations run).
            SqliteConnection.ClearAllPools();

            string stamp = _Clock().ToUniversalTime().ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture);
            string folderName = BackupFolderPrefix + stamp + "-v" + result.CurrentVersion + "-to-v" + result.TargetVersion;
            string folder = Path.Combine(BackupRoot(), folderName);
            int suffix = 1;
            while (Directory.Exists(folder))
            {
                folder = Path.Combine(BackupRoot(), folderName + "-" + suffix.ToString(CultureInfo.InvariantCulture));
                suffix++;
            }

            Directory.CreateDirectory(folder);
            string fileName = Path.GetFileName(source);
            long bytes = 0;
            foreach (string suffixName in new[] { "", "-wal", "-shm" })
            {
                string from = source + suffixName;
                if (!File.Exists(from)) continue;
                string to = Path.Combine(folder, fileName + suffixName);
                File.Copy(from, to, false);
                bytes += new FileInfo(to).Length;
            }

            result.BackupDirectory = folder;
            _Logging.Warn(_Header + "schema migrations pending (v" + result.CurrentVersion + " -> v" + result.TargetVersion + "); " +
                "backed up the SQLite database (" + bytes + " bytes) to " + folder + " before migrating. " +
                "To roll back: stop Armada, copy the files from that folder over " + source + ", and start the previous version.");

            result.BackupsPruned = PruneBackups();
        }

        private int PruneBackups()
        {
            int keep = _Settings.Database.MigrationBackupRetentionCount;
            List<string> backups = ListBackups();
            int pruned = 0;
            foreach (string old in backups.Skip(keep))
            {
                try
                {
                    Directory.Delete(old, true);
                    pruned++;
                    _Logging.Info(_Header + "deleted old pre-migration backup " + old + " (keeping the newest " + keep + ")");
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    _Logging.Warn(_Header + "could not delete old pre-migration backup " + old + ": " + ex.Message);
                }
            }

            return pruned;
        }

        private static int ConfirmedInEnvironment(Func<string, string?> readEnvironment)
        {
            string? text = readEnvironment(ConfirmBackupEnvVar);
            return !String.IsNullOrWhiteSpace(text) && Int32.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int version) ? version : 0;
        }

        private void CheckServerProvider(MigrationBackupResult result)
        {
            DatabaseSettings db = _Settings.Database;
            string command = BuildDumpCommand(db, result.TargetVersion) ?? "";
            result.DumpCommand = command;

            // The upgrade to 2.0 drops tables, so a number set once and forgotten, such as 9999, does not confirm it.
            bool required = result.IsUpgradeTo20 || db.RequireBackupConfirmationForMigrations;
            bool covered = result.IsUpgradeTo20
                ? ConfirmsExactly(db, _ReadEnvironment, result.TargetVersion)
                : Math.Max(db.ConfirmedBackupForSchemaVersion, ConfirmedInEnvironment(_ReadEnvironment)) >= result.TargetVersion;
            string banner = "==================== DATABASE UPGRADE ====================";
            _Logging.Warn(_Header + banner);
            _Logging.Warn(_Header + db.Type + " database " + db.DatabaseName + " on " + db.Hostname + " will be migrated from schema v" +
                result.CurrentVersion + " to v" + result.TargetVersion + ". Armada does not back up server databases itself.");
            _Logging.Warn(_Header + "Back it up first, for example: " + command);

            if (required && !covered)
            {
                string message = db.Type + " database " + db.DatabaseName + " has pending schema migrations (v" + result.CurrentVersion +
                    " -> v" + result.TargetVersion + ") and " +
                    (result.IsUpgradeTo20
                        ? "the upgrade to 2.0 drops the tables it has moved, so going back means restoring a backup. It needs a backup confirmed for exactly v" + result.TargetVersion + ". "
                        : "Database.RequireBackupConfirmationForMigrations is true. ") +
                    "Back up the database (for example: " + command + "), then confirm by setting Database.ConfirmedBackupForSchemaVersion to " +
                    result.TargetVersion + " in settings.json or the " + ConfirmBackupEnvVar + " environment variable to " + result.TargetVersion +
                    ", and start Armada again. See docs/UPGRADING.md.";
                _Logging.Alert(_Header + "refusing to migrate: " + message);
                _Logging.Warn(_Header + banner);
                throw new MigrationBackupRequiredException(message, result.CurrentVersion, result.TargetVersion);
            }

            if (covered)
                _Logging.Warn(_Header + "backup confirmed for schema v" + result.TargetVersion + "; migrating.");
            else
                _Logging.Warn(_Header + "migrating now. Set Database.RequireBackupConfirmationForMigrations to true to make startup wait for a confirmed backup.");
            _Logging.Warn(_Header + banner);
        }

        #endregion
    }
}
