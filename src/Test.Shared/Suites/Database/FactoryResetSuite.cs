namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Server;
    using Armada.Server.Responses;
    using Microsoft.Data.Sqlite;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <see cref="FactoryResetService"/> on the configured provider. On SQLite the open database becomes a new one, which the
    /// same driver keeps using, and the docks, repos and logs directories are emptied while the settings file stays; with a
    /// captain working the reset deletes nothing. On PostgreSQL the reset is refused and deletes nothing, rows nor
    /// directories.
    /// </summary>
    public sealed class FactoryResetSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Database.FactoryReset";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("reset_or_refuse_by_provider", "SQLite gets a new database under the open driver; PostgreSQL is refused and keeps every row and directory", TestTags.Positive, ResetOrRefuseAsync),
                Case("refused_while_a_captain_works", "With a captain working the reset is refused and deletes nothing", TestTags.Negative, WorkingCaptainAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Factory reset", cases);
        }

        #endregion

        #region Private-Methods

        private static async Task ResetOrRefuseAsync(TestDatabase testDb, ArmadaSettings settings)
        {
            DatabaseDriver db = testDb.Driver;
            Fleet fleet = await db.Fleets.CreateAsync(new Fleet { Name = "before-reset" }).ConfigureAwait(false);
            int version = await db.GetSchemaVersionAsync().ConfigureAwait(false);
            FactoryResetService service = new FactoryResetService(db, settings, Quiet());

            if (!TestDatabaseConfig.IsSqlite)
            {
                FactoryResetRefusedException refused = await ExpectRefusalAsync(service).ConfigureAwait(false);
                AssertEqual(400, refused.StatusCode);
                AssertEqual(FactoryResetErrorDetail.SqliteOnlyCode, refused.Detail.Code);
                AssertEqual(0, refused.Detail.Deleted.Count, "nothing deleted");
                AssertContains("nothing was deleted", refused.Message);
                AssertNotNull(await db.Fleets.ReadAsync(fleet.Id).ConfigureAwait(false), "the row is still there");
                AssertNothingDeleted(settings);
                return;
            }

            ServerResetResult result = await service.ResetAsync().ConfigureAwait(false);
            AssertEqual("reset_complete", result.Status);
            AssertEqual("database,docks,repos,logs", String.Join(",", result.Deleted));
            AssertNull(await db.Fleets.ReadAsync(fleet.Id).ConfigureAwait(false), "the open driver sees the new database");
            AssertEqual(version, await db.GetSchemaVersionAsync().ConfigureAwait(false), "the new database is at the current schema version");
            Fleet after = await db.Fleets.CreateAsync(new Fleet { Name = "after-reset" }).ConfigureAwait(false);
            AssertNotNull(await db.Fleets.ReadAsync(after.Id).ConfigureAwait(false), "the open driver writes to the new database");
            AssertTrue(File.Exists(settings.Database.Filename), "the database file was never deleted");
            AssertTrue(File.Exists(settings.SettingsFilePath), "the settings file is kept");
            AssertFalse(File.Exists(Path.Combine(settings.DocksDirectory, "dock.txt")), "docks emptied");
            AssertFalse(File.Exists(Path.Combine(settings.ReposDirectory, "repo.txt")), "repos emptied");
            AssertFalse(File.Exists(Path.Combine(settings.LogDirectory, "old.log")), "logs emptied");
            AssertTrue(Directory.Exists(settings.DocksDirectory), "the directories exist again");
        }

        private static async Task WorkingCaptainAsync(TestDatabase testDb, ArmadaSettings settings)
        {
            DatabaseDriver db = testDb.Driver;
            Fleet fleet = await db.Fleets.CreateAsync(new Fleet { Name = "kept" }).ConfigureAwait(false);
            Captain captain = await db.Captains.CreateAsync(new Captain { Name = "busy", Runtime = AgentRuntimeEnum.Codex }).ConfigureAwait(false);
            await db.Captains.UpdateStateAsync(captain.Id, CaptainStateEnum.Working).ConfigureAwait(false);

            FactoryResetRefusedException refused = await ExpectRefusalAsync(new FactoryResetService(db, settings, Quiet())).ConfigureAwait(false);
            if (TestDatabaseConfig.IsSqlite)
            {
                AssertEqual(409, refused.StatusCode);
                AssertEqual(FactoryResetErrorDetail.WorkRunningCode, refused.Detail.Code);
                AssertContains("Stop all captains", refused.Message);
            }
            else
            {
                AssertEqual(FactoryResetErrorDetail.SqliteOnlyCode, refused.Detail.Code);
            }

            AssertNotNull(await db.Fleets.ReadAsync(fleet.Id).ConfigureAwait(false), "the row is still there");
            AssertNothingDeleted(settings);
        }

        private static async Task<FactoryResetRefusedException> ExpectRefusalAsync(FactoryResetService service)
        {
            try
            {
                await service.ResetAsync().ConfigureAwait(false);
            }
            catch (FactoryResetRefusedException ex)
            {
                return ex;
            }

            throw new AssertionException("the reset was expected to be refused");
        }

        private static void AssertNothingDeleted(ArmadaSettings settings)
        {
            AssertTrue(File.Exists(Path.Combine(settings.DocksDirectory, "dock.txt")), "docks kept");
            AssertTrue(File.Exists(Path.Combine(settings.ReposDirectory, "repo.txt")), "repos kept");
            AssertTrue(File.Exists(Path.Combine(settings.LogDirectory, "old.log")), "logs kept");
            AssertTrue(File.Exists(settings.SettingsFilePath), "settings kept");
        }

        private static ArmadaSettings SettingsFor(TestDatabase testDb)
        {
            string dataDir = TestTemp.NewDirectory("factory_reset");
            ArmadaSettings settings = new ArmadaSettings();
            settings.DataDirectory = dataDir;
            settings.SettingsFilePath = Path.Combine(dataDir, "settings.json");
            settings.LogDirectory = Path.Combine(dataDir, "logs");
            settings.DocksDirectory = Path.Combine(dataDir, "docks");
            settings.ReposDirectory = Path.Combine(dataDir, "repos");
            if (TestDatabaseConfig.IsSqlite)
            {
                string file = new SqliteConnectionStringBuilder(testDb.ConnectionString).DataSource;
                settings.Database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = file };
            }
            else
            {
                settings.Database = new DatabaseSettings { Type = TestDatabaseConfig.Type };
            }

            Directory.CreateDirectory(settings.LogDirectory);
            Directory.CreateDirectory(settings.DocksDirectory);
            Directory.CreateDirectory(settings.ReposDirectory);
            File.WriteAllText(settings.SettingsFilePath, "{}");
            File.WriteAllText(Path.Combine(settings.DocksDirectory, "dock.txt"), "dock");
            File.WriteAllText(Path.Combine(settings.ReposDirectory, "repo.txt"), "repo");
            File.WriteAllText(Path.Combine(settings.LogDirectory, "old.log"), "log");
            return settings;
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<TestDatabase, ArmadaSettings, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async (CancellationToken ct) =>
            {
                using (TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    await body(testDb, SettingsFor(testDb)).ConfigureAwait(false);
                }
            }, tags: new List<string> { tag, TestTags.Database });
        }

        #endregion
    }
}
