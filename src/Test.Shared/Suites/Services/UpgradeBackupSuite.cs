namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Microsoft.Data.Sqlite;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Database;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.6: the backup rules of the upgrade to 2.0. SQLite gets one checked backup that is never pruned and not taken
    /// again when a run resumes, and the upgrade stops while another connection holds the database. PostgreSQL needs a
    /// backup confirmed for exactly the target version. Databases are put back to version 155 and upgraded with test
    /// migrations above every real one, so the cases hold whatever the real list ends with.
    /// </summary>
    public sealed class UpgradeBackupSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.UpgradeBackup";
        private const int _Before = MigrationBackupService.LastSchemaVersionBefore20;
        private const int _Target = 902;

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("one_checked_backup_is_kept", "The upgrade to 2.0 takes one checked single-file backup that later pruning leaves alone", TestTags.Positive, KeptAsync),
                Case("interrupted_run_resumes_without_a_second_backup", "A run interrupted between two migrations resumes on the backup of the first run, and the next upgrade is an ordinary one", TestTags.Positive, ResumeAsync),
                Case("restart_before_any_change", "A run that failed before the first 2.0 migration uses its backup again only while the database is unchanged", TestTags.Positive, RestartAsync),
                Case("pending_removals_need_the_backup", "A database at the target version whose old tables are still there gets the rules of the upgrade", TestTags.Positive, PendingRemovalsAsync),
                Case("database_in_use_stops", "The upgrade stops and changes nothing while another connection holds the database, also an idle one", TestTags.Negative, InUseAsync),
                Case("damaged_database_stops", "A copy that does not pass the integrity check stops the upgrade and is not kept", TestTags.Negative, DamagedAsync),
                Case("postgresql_needs_the_exact_version", "PostgreSQL refuses the upgrade to 2.0 until the backup is confirmed for exactly the target version", TestTags.Negative, PostgresqlAsync),
                Case("ordinary_databases_are_unaffected", "New databases and databases past the upgrade keep the rules they had", TestTags.Positive, OrdinaryAsync),
                Case("configured_provider_upgrade", "The whole upgrade runs on the configured provider, with the backup or the confirmation it needs", TestTags.Positive, ConfiguredAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Backup of the upgrade to 2.0 (AG-1.6)", cases);
        }

        private static async Task KeptAsync(CancellationToken ct)
        {
            ArmadaSettings settings = await DatabaseBefore20Async("kept", ct);
            settings.Database.MigrationBackupRetentionCount = 1;
            MigrationBackupResult result;
            using (DatabaseDriver driver = Driver(settings, Plan())) result = await Service(settings).MigrateAsync(driver, ct);

            AssertTrue(result.IsUpgradeTo20 && !result.BackupResumed, "a first run of the upgrade to 2.0");
            string folder = result.BackupDirectory!;
            AssertStartsWith(SqliteUpgradeBackup.FolderPrefix, Path.GetFileName(folder), "folder name");
            AssertTrue(Path.GetFileName(folder).EndsWith("-v" + _Before + "-to-v" + _Target, StringComparison.Ordinal), "folder names the versions");
            AssertEqual("armada.db," + SqliteUpgradeBackup.RecordFileName, string.Join(",", Directory.GetFiles(folder).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal)), "one database file and the record");
            AssertEqual(_Before.ToString(), await ScalarAsync(Path.Combine(folder, "armada.db"), "SELECT MAX(version) FROM schema_migrations"), "the copy has the old schema");
            AssertEqual("1", await ScalarAsync(Path.Combine(folder, "armada.db"), "SELECT COUNT(*) FROM fleets"), "the copy has the data");
            AssertNotNull(Record(folder).CompletedUtc, "the upgrade is recorded as finished");
            if (!OperatingSystem.IsWindows())
                AssertEqual(File.GetUnixFileMode(settings.Database.Filename), File.GetUnixFileMode(Path.Combine(folder, "armada.db")), "the copy is as private as the database");

            // Two later, ordinary upgrades with room for one backup.
            for (int version = _Target + 1; version <= _Target + 2; version++)
            {
                using DatabaseDriver later = Driver(settings, Plan(upTo: version));
                MigrationBackupResult ordinary = await Service(settings).MigrateAsync(later, ct);
                AssertFalse(ordinary.IsUpgradeTo20, "version " + version + " is an ordinary upgrade");
                AssertStartsWith(MigrationBackupService.BackupFolderPrefix, Path.GetFileName(ordinary.BackupDirectory!), "ordinary backup");
            }

            AssertTrue(Directory.Exists(folder), "the kept backup survives pruning");
            AssertEqual(2, Directory.GetDirectories(Backups(settings)).Length, "one kept, one ordinary");
        }

        private static async Task ResumeAsync(CancellationToken ct)
        {
            ArmadaSettings settings = await DatabaseBefore20Async("resume", ct);
            using (DatabaseDriver failing = Driver(settings, Plan(failAt: _Target)))
                await AssertThrowsAsync<SchemaVerificationException>(() => Service(settings).MigrateAsync(failing, ct), "the first run stops").ConfigureAwait(false);
            string folder = Directory.GetDirectories(Backups(settings)).Single();
            AssertNull(Record(folder).CompletedUtc, "not finished");
            AssertEqual((_Target - 1).ToString(), await ScalarAsync(settings.Database.Filename, "SELECT MAX(version) FROM schema_migrations"), "stopped between two migrations");

            using (DatabaseDriver driver = Driver(settings, Plan()))
            {
                MigrationBackupResult resumed = await Service(settings).MigrateAsync(driver, ct);
                AssertTrue(resumed.IsUpgradeTo20 && resumed.BackupResumed, "the second run resumes");
                AssertEqual(folder, resumed.BackupDirectory, "on the same backup");
                AssertFalse((await Service(settings).PrepareAsync(driver, ct)).MigrationsPending, "finished");
            }

            AssertEqual(1, Directory.GetDirectories(Backups(settings)).Length, "one backup");
            AssertEqual(_Before.ToString(), await ScalarAsync(Path.Combine(folder, "armada.db"), "SELECT MAX(version) FROM schema_migrations"), "it still holds the old schema");
            AssertNotNull(Record(folder).CompletedUtc, "finished");
            using DatabaseDriver later = Driver(settings, Plan(upTo: _Target + 1));
            AssertFalse((await Service(settings).PrepareAsync(later, ct)).IsUpgradeTo20, "the next upgrade is an ordinary one");
        }

        private static async Task RestartAsync(CancellationToken ct)
        {
            ArmadaSettings settings = await DatabaseBefore20Async("restart", ct);
            string first;
            using (DatabaseDriver driver = Driver(settings, Plan())) first = (await Service(settings).PrepareAsync(driver, ct)).BackupDirectory!;
            for (int i = 0; i < 2; i++)
            {
                // What a service manager does with an Admiral that stops: start it again. The old version also turns WAL mode on.
                await ScalarAsync(settings.Database.Filename, "PRAGMA journal_mode=WAL");
                using DatabaseDriver driver = Driver(settings, Plan());
                MigrationBackupResult again = await Service(settings).PrepareAsync(driver, ct);
                AssertTrue(again.BackupResumed, "start " + (i + 2) + " uses the backup");
                AssertEqual(first, again.BackupDirectory, "the same backup");
            }

            AssertEqual(1, Directory.GetDirectories(Backups(settings)).Length, "one backup");

            // The old version was used for a while before the next try.
            await ScalarAsync(settings.Database.Filename, "UPDATE fleets SET name = 'renamed since'");
            using DatabaseDriver last = Driver(settings, Plan());
            MigrationBackupResult fresh = await Service(settings).PrepareAsync(last, ct);
            AssertFalse(fresh.BackupResumed, "a stale backup does not serve");
            AssertEqual("renamed since", await ScalarAsync(Path.Combine(fresh.BackupDirectory!, "armada.db"), "SELECT name FROM fleets"), "the new backup is current");
            AssertTrue(Directory.Exists(first), "the earlier one is kept");
        }

        private static async Task PendingRemovalsAsync(CancellationToken ct)
        {
            ArmadaSettings settings = await DatabaseBefore20Async("removals", ct);
            SchemaRemoval removal = SchemaRemoval.OfTable("persona_escalation_rungs", "Test", "Moved.", "Counted.", new TestCountVerification("rungs", "SELECT 1", "SELECT 2"));
            SchemaRemoval verified = SchemaRemoval.OfTable("persona_escalation_rungs", "Test", "Moved.", "Nothing to keep.");
            using (DatabaseDriver failing = Driver(settings, Plan(removals: removal)))
                await AssertThrowsAsync<SchemaVerificationException>(() => Service(settings).MigrateAsync(failing, ct), "the verification stops the run").ConfigureAwait(false);
            string folder = Directory.GetDirectories(Backups(settings)).Single();

            using DatabaseDriver driver = Driver(settings, Plan(removals: verified));
            AssertEqual(0, await driver.GetPendingMigrationCountAsync(ct), "every migration is recorded");
            MigrationBackupResult resumed = await Service(settings).MigrateAsync(driver, ct);
            AssertTrue(resumed.IsUpgradeTo20 && resumed.BackupResumed, "the closing phase alone still counts as the upgrade");
            AssertEqual(folder, resumed.BackupDirectory, "the same backup");
            AssertEqual(0, (await driver.GetPendingRemovalsAsync(ct)).Count, "dropped");
            AssertNotNull(Record(folder).CompletedUtc, "finished");
        }

        private static async Task InUseAsync(CancellationToken ct)
        {
            ArmadaSettings settings = await DatabaseBefore20Async("inuse", ct);
            string path = settings.Database.Filename;
            using (SqliteConnection other = new SqliteConnection("Data Source=" + path + ";Pooling=False"))
            {
                // An idle 1.x process: it opened the database in WAL mode, read something and waits for its next call.
                await other.OpenAsync(ct);
                using (SqliteCommand command = other.CreateCommand())
                {
                    command.CommandText = "PRAGMA journal_mode=WAL; SELECT COUNT(*) FROM fleets;";
                    await command.ExecuteScalarAsync(ct);
                }

                using DatabaseDriver driver = Driver(settings, Plan());
                MigrationStoppedException? stopped = null;
                try { await Service(settings).MigrateAsync(driver, ct); }
                catch (MigrationStoppedException ex) { stopped = ex; }
                AssertNotNull(stopped, "stopped");
                AssertContains(path, stopped!.Message, "message names the database");
                AssertContains("armada mcp stdio", stopped.Message, "message names the usual cause");
                AssertFalse(Directory.Exists(Backups(settings)), "no backup folder");
            }

            AssertEqual(_Before.ToString(), await ScalarAsync(path, "SELECT MAX(version) FROM schema_migrations"), "nothing migrated");
            using DatabaseDriver free = Driver(settings, Plan());
            AssertNotNull((await Service(settings).MigrateAsync(free, ct)).BackupDirectory, "the upgrade runs once the database is free");
        }

        private static async Task DamagedAsync(CancellationToken ct)
        {
            ArmadaSettings settings = await DatabaseBefore20Async("damaged", ct);
            string path = settings.Database.Filename;
            await ScalarAsync(path, "PRAGMA journal_mode=DELETE");
            long page = Int64.Parse(await ScalarAsync(path, "SELECT rootpage FROM sqlite_master WHERE name = 'fleets'"));
            long size = Int64.Parse(await ScalarAsync(path, "PRAGMA page_size"));
            using (FileStream file = new FileStream(path, FileMode.Open, FileAccess.Write))
            {
                file.Seek((page - 1) * size, SeekOrigin.Begin);
                file.Write(Enumerable.Repeat((byte)0xA5, (int)size).ToArray());
            }

            using DatabaseDriver driver = Driver(settings, Plan());
            await AssertThrowsAsync<MigrationStoppedException>(() => Service(settings).MigrateAsync(driver, ct), "a damaged copy is no backup").ConfigureAwait(false);
            AssertEqual(0, Directory.GetDirectories(Backups(settings)).Length, "the copy is not kept");
            AssertEqual(_Before.ToString(), await ScalarAsync(path, "SELECT MAX(version) FROM schema_migrations"), "nothing migrated");
        }

        private static async Task PostgresqlAsync(CancellationToken ct)
        {
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = TestTemp.NewDirectory("upgrade_backup_pg") };
            settings.Database = new DatabaseSettings { Type = DatabaseTypeEnum.Postgresql, Hostname = "db.example.internal", DatabaseName = "armada_prod" };
            string? environment = null;
            MigrationBackupService service = new MigrationBackupService(settings, QuietLogging(), null, name => name == MigrationBackupService.ConfirmBackupEnvVar ? environment : null);

            MigrationBackupRequiredException? refused = null;
            try { await service.PrepareForVersionsAsync(_Before, 160, ct); }
            catch (MigrationBackupRequiredException ex) { refused = ex; }
            AssertNotNull(refused, "refused although confirmation is not required by the settings");
            AssertContains("exactly v160", refused!.Message, "message");
            AssertContains("pg_dump", refused.Message, "dump command");

            foreach (int wrong in new[] { _Before, 159, 161, 9999 })
            {
                settings.Database.ConfirmedBackupForSchemaVersion = wrong;
                await AssertThrowsAsync<MigrationBackupRequiredException>(() => service.PrepareForVersionsAsync(_Before, 160, ct), "a confirmation for " + wrong).ConfigureAwait(false);
            }

            environment = "160";
            AssertTrue((await service.PrepareForVersionsAsync(_Before, 160, ct)).IsUpgradeTo20, "the environment confirms, also beside another number in the settings");
            environment = null;
            settings.Database.ConfirmedBackupForSchemaVersion = 160;
            AssertTrue((await service.PrepareForVersionsAsync(_Before, 160, ct)).MigrationsPending, "the settings confirm");

            settings.Database.ConfirmedBackupForSchemaVersion = 0;
            await AssertThrowsAsync<MigrationBackupRequiredException>(() => service.PrepareForVersionsAsync(160, 160, true, ct), "old tables still there at the target version").ConfigureAwait(false);
        }

        private static async Task OrdinaryAsync(CancellationToken ct)
        {
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = TestTemp.NewDirectory("upgrade_backup_ordinary") };
            settings.Database = new DatabaseSettings { Type = DatabaseTypeEnum.Postgresql };
            MigrationBackupService service = new MigrationBackupService(settings, QuietLogging(), null, _ => null);
            AssertFalse((await service.PrepareForVersionsAsync(0, 160, ct)).MigrationsPending, "a new database");
            AssertFalse((await service.PrepareForVersionsAsync(140, _Before, ct)).IsUpgradeTo20, "a build that does not reach 2.0");
            AssertFalse((await service.PrepareForVersionsAsync(_Before + 1, 160, ct)).IsUpgradeTo20, "a database past the upgrade");
            AssertFalse((await service.PrepareForVersionsAsync(160, 160, ct)).MigrationsPending, "a current database");

            settings.Database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(settings.DataDirectory, "armada.db") };
            using DatabaseDriver driver = Driver(settings, Plan(removals: SchemaRemoval.OfTable("persona_escalation_rungs", "Test", "Moved.", "Nothing to keep.")));
            MigrationBackupResult result = await Service(settings).MigrateAsync(driver, ct);
            AssertFalse(result.MigrationsPending, "a new database needs no backup");
            AssertFalse(Directory.Exists(Backups(settings)), "no backup folder");
            AssertEqual(0, (await driver.GetPendingRemovalsAsync(ct)).Count, "a new database ends without the old tables");
        }

        private static async Task ConfiguredAsync(CancellationToken ct)
        {
            string dataDirectory = TestTemp.NewDirectory("upgrade_backup_provider");
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("upgradebackup", dataDirectory, ct);
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = dataDirectory, Database = isolated.Settings };
            await FillAsync(settings, ct);
            using DatabaseDriver driver = Driver(settings, Plan(removals: SchemaRemoval.OfColumn("credentials", "bearer_token", "Test", "Hashed.", "Nothing to keep.")));
            if (isolated.Type == DatabaseTypeEnum.Postgresql)
            {
                settings.Database.ConfirmedBackupForSchemaVersion = _Target + 1;
                await AssertThrowsAsync<MigrationBackupRequiredException>(() => Service(settings).MigrateAsync(driver, ct), "refused").ConfigureAwait(false);
                AssertEqual(_Before, await driver.GetSchemaVersionAsync(ct), "nothing migrated");
                settings.Database.ConfirmedBackupForSchemaVersion = _Target;
            }

            MigrationBackupResult result = await Service(settings).MigrateAsync(driver, ct);
            AssertTrue(result.IsUpgradeTo20, "the upgrade to 2.0");
            AssertEqual(isolated.Type == DatabaseTypeEnum.Sqlite, result.BackupDirectory != null, "only SQLite is copied");
            AssertEqual(_Target, await driver.GetSchemaVersionAsync(ct), "migrated");
            AssertEqual(0, (await driver.GetPendingRemovalsAsync(ct)).Count, "closed");
            AssertEqual(1L, await isolated.CountAsync("fleets", ct), "data kept");
        }

        /// <summary>
        /// Test migrations 901 to <paramref name="upTo"/>. The one at <paramref name="failAt"/> stops in a data step.
        /// </summary>
        private static SchemaPlan Plan(int upTo = _Target, int failAt = 0, params SchemaRemoval[] removals)
        {
            SchemaMigrationDefinition[] further = Enumerable.Range(901, upTo - 900).Select(version =>
            {
                SchemaMigrationDefinition definition = new SchemaMigrationDefinition(version, "Test migration " + version);
                if (version == failAt) definition.DataStep(new TestDataStep("fail", 1, (context, token) => throw new SchemaVerificationException("fail", new[] { "stopped by the test" })));
                return definition.CreateIndex(new SchemaIndex("idx_test_" + version, "fleets", false, "name"));
            }).ToArray();
            return new SchemaPlan(removals, further);
        }

        private static async Task<ArmadaSettings> DatabaseBefore20Async(string label, CancellationToken ct)
        {
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = TestTemp.NewDirectory("upgrade_backup_" + label) };
            settings.Database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(settings.DataDirectory, "armada.db") };
            await FillAsync(settings, ct);
            return settings;
        }

        private static async Task FillAsync(ArmadaSettings settings, CancellationToken ct)
        {
            using (DatabaseDriver driver = Driver(settings, new SchemaPlan(Array.Empty<SchemaRemoval>())))
            {
                await driver.InitializeAsync(ct);
                await driver.Fleets.CreateAsync(new Fleet("Upgrade Fleet"), ct);
            }

            string rewind = "DELETE FROM schema_migrations WHERE version > " + _Before;
            if (settings.Database.Type == DatabaseTypeEnum.Sqlite)
            {
                await ScalarAsync(settings.Database.Filename, rewind);
                SqliteConnection.ClearAllPools();
                return;
            }

            using Npgsql.NpgsqlConnection connection = new Npgsql.NpgsqlConnection(settings.Database.GetConnectionString());
            await connection.OpenAsync(ct);
            using Npgsql.NpgsqlCommand command = new Npgsql.NpgsqlCommand(rewind, connection);
            await command.ExecuteNonQueryAsync(ct);
        }

        private static DatabaseDriver Driver(ArmadaSettings settings, SchemaPlan plan)
        {
            DatabaseDriver driver = DatabaseDriverFactory.Create(settings.Database, QuietLogging());
            driver.SchemaPlan = plan;
            return driver;
        }

        private static MigrationBackupService Service(ArmadaSettings settings)
        {
            return new MigrationBackupService(settings, QuietLogging(), null, _ => null) { DatabaseInUseWaitSeconds = 2 };
        }

        private static string Backups(ArmadaSettings settings)
        {
            return Path.Combine(settings.DataDirectory, "backups");
        }

        private static UpgradeBackupRecord Record(string folder)
        {
            return JsonSerializer.Deserialize<UpgradeBackupRecord>(File.ReadAllText(Path.Combine(folder, SqliteUpgradeBackup.RecordFileName)))!;
        }

        private static async Task<string> ScalarAsync(string path, string sql)
        {
            using SqliteConnection connection = new SqliteConnection("Data Source=" + path + ";Pooling=False");
            await connection.OpenAsync();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            return Convert.ToString(await command.ExecuteScalarAsync()) ?? "";
        }

        private static LoggingModule QuietLogging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
