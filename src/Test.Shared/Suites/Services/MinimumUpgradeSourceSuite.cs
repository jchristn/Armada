namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Threading;
    using System.Threading.Tasks;

    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server.Mcp.Tools;
    using Microsoft.Data.Sqlite;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The oldest installation 2.0.0 upgrades: a database older than 1.7.0 is refused at startup and on restore with the
    /// version to install first, and nothing is written to it; a new database and one of 1.7.0 are accepted.
    /// </summary>
    public sealed class MinimumUpgradeSourceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.MinimumUpgradeSource";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("version_boundaries", "Schema 0 is new, 1 to 153 is too old, 154 is 1.7.0", TestTags.Positive, ct =>
            {
                AssertFalse(MinimumUpgradeSource.IsTooOld(0), "new");
                AssertTrue(MinimumUpgradeSource.IsTooOld(1), "first");
                AssertTrue(MinimumUpgradeSource.IsTooOld(153), "just before 1.7.0");
                AssertFalse(MinimumUpgradeSource.IsTooOld(154), "1.7.0");
                AssertFalse(MinimumUpgradeSource.IsTooOld(155), "1.8.0");
                return Task.CompletedTask;
            }));

            cases.Add(Case("old_database_is_refused_unchanged", "An older SQLite database is refused, names 1.7.0, and keeps its schema version", TestTags.Negative, async ct =>
            {
                string directory = TestTemp.NewDirectory("min_upgrade_old");
                try
                {
                    ArmadaSettings settings = await CreateAsync(directory, 153, ct).ConfigureAwait(false);
                    using DatabaseDriver driver = DatabaseDriverFactory.Create(settings.Database, QuietLogging());
                    string message = "";
                    try { await MinimumUpgradeSource.RequireAsync(driver, settings.Database, ct).ConfigureAwait(false); }
                    catch (UpgradeSourceTooOldException ex) { message = ex.Message; AssertEqual(153, ex.CurrentVersion, "version"); }
                    AssertContains("Install Armada 1.7.0, start it once", message, "what to do");
                    AssertContains("Nothing was changed", message, "state");
                    AssertEqual(153, await driver.GetSchemaVersionAsync(ct).ConfigureAwait(false), "schema untouched");
                    AssertFalse(Directory.Exists(Path.Combine(directory, "backups")), "no backup folder");
                }
                finally { SqliteConnection.ClearAllPools(); TestTemp.TryDelete(directory); }
            }));

            cases.Add(Case("new_and_supported_databases_are_accepted", "A missing SQLite file is not created, and a 1.7.0 database passes", TestTags.Positive, async ct =>
            {
                string directory = TestTemp.NewDirectory("min_upgrade_ok");
                try
                {
                    ArmadaSettings missing = SettingsFor(directory, "missing.db");
                    using (DatabaseDriver driver = DatabaseDriverFactory.Create(missing.Database, QuietLogging()))
                        await MinimumUpgradeSource.RequireAsync(driver, missing.Database, ct).ConfigureAwait(false);
                    AssertFalse(File.Exists(missing.Database.Filename), "file not created");

                    ArmadaSettings current = await CreateAsync(directory, 154, ct).ConfigureAwait(false);
                    using (DatabaseDriver driver = DatabaseDriverFactory.Create(current.Database, QuietLogging()))
                        await MinimumUpgradeSource.RequireAsync(driver, current.Database, ct).ConfigureAwait(false);
                }
                finally { SqliteConnection.ClearAllPools(); TestTemp.TryDelete(directory); }
            }));

            cases.Add(Case("old_backup_is_refused_before_anything_changes", "Restoring a backup older than 1.7.0 is refused and the live database keeps its data", TestTags.Negative, async ct =>
            {
                string directory = TestTemp.NewDirectory("min_upgrade_restore");
                try
                {
                    string oldDirectory = Path.Combine(directory, "old");
                    Directory.CreateDirectory(oldDirectory);
                    ArmadaSettings old = await CreateAsync(oldDirectory, 120, ct).ConfigureAwait(false);
                    SqliteConnection.ClearAllPools();
                    string zip = Path.Combine(directory, "old.zip");
                    using (ZipArchive archive = ZipFile.Open(zip, ZipArchiveMode.Create)) archive.CreateEntryFromFile(old.Database.Filename, "armada.db");

                    ArmadaSettings live = await CreateAsync(directory, 0, ct).ConfigureAwait(false);
                    using DatabaseDriver driver = DatabaseDriverFactory.Create(live.Database, QuietLogging());
                    int before = await driver.GetSchemaVersionAsync(ct).ConfigureAwait(false);
                    BackupValidationFailureEnum? reason = null;
                    try { await McpToolHelpers.PerformRestoreAsync(driver, live, zip).ConfigureAwait(false); }
                    catch (BackupValidationException ex) { reason = ex.Reason; AssertContains("1.7.0", ex.Message, "names the release"); }
                    AssertEqual((BackupValidationFailureEnum?)BackupValidationFailureEnum.ReleaseTooOld, reason, "reason");
                    AssertEqual(before, await driver.GetSchemaVersionAsync(ct).ConfigureAwait(false), "live schema");
                    AssertFalse(Directory.Exists(Path.Combine(directory, "backups")), "no safety backup was needed");
                }
                finally { SqliteConnection.ClearAllPools(); TestTemp.TryDelete(directory); }
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Oldest supported upgrade", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static LoggingModule QuietLogging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static ArmadaSettings SettingsFor(string directory, string file)
        {
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = directory };
            settings.Database.Type = DatabaseTypeEnum.Sqlite;
            settings.Database.Filename = Path.Combine(directory, file);
            return settings;
        }

        // A database whose migration ledger ends at the given version; 0 leaves it current.
        private static async Task<ArmadaSettings> CreateAsync(string directory, int version, CancellationToken token)
        {
            ArmadaSettings settings = SettingsFor(directory, "armada.db");
            using (SqliteDatabaseDriver driver = new SqliteDatabaseDriver("Data Source=" + settings.Database.Filename, QuietLogging()))
                await driver.InitializeAsync(token).ConfigureAwait(false);
            if (version <= 0) return settings;
            using SqliteConnection connection = new SqliteConnection("Data Source=" + settings.Database.Filename);
            await connection.OpenAsync(token).ConfigureAwait(false);
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "DELETE FROM schema_migrations WHERE version > " + version + ";";
            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            return settings;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: body, tags: new[] { tag });
        }

        #endregion
    }
}
