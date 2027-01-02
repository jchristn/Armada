namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// An Admiral whose standard output is not a terminal (Docker, systemd, launchd) still prints its log lines there, and the
    /// tests that kill an Admiral at such a line say so when it never came.
    /// </summary>
    public sealed class AdmiralConsoleLogSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.AdmiralConsoleLog";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "The log lines of an Admiral whose output is redirected", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "redirected_output_has_log_lines", "An Admiral with redirected output prints its log lines, without color codes", ct => RedirectedAsync(true, ct),
                    tags: new List<string> { TestTags.Positive, TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, "redirected_output_without_syslog", "An Admiral without syslog servers prints its log lines too", ct => RedirectedAsync(false, ct),
                    tags: new List<string> { TestTags.Positive, TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, "never_killed_says_so", "A test Admiral that was to be killed, and got ready or exited instead, fails with an error that says so", NeverKilledAsync,
                    tags: new List<string> { TestTags.Negative, TestTags.EndToEnd })
            });
        }

        #endregion

        #region Private-Methods

        private static async Task RedirectedAsync(bool syslog, CancellationToken ct)
        {
            string directory = TestTemp.NewDirectory("consolelog");
            try
            {
                using IsolatedTestDatabase database = await IsolatedTestDatabase.CreateAsync("consolelog", directory, ct).ConfigureAwait(false);
                ArmadaSettings settings = SettingsFor(database, directory);
                AssertTrue(settings.SyslogServers.Count > 0, "a syslog server is the default, and the logger is made in another way without one");
                if (!syslog) settings.SyslogServers.Clear();

                using UpgradeAdmiralProcess admiral = await UpgradeAdmiralProcess.StartAsync(settings).ConfigureAwait(false);
                string output = admiral.Output;
                AssertContains("Admiral running on port " + settings.AdmiralPort, output, "the capture sees what the Admiral prints itself");
                AssertContains("[Program] starting Admiral on port " + settings.AdmiralPort, output, "its first log line");
                AssertContains("applying migration v1:", output, "the log lines of the database");
                AssertFalse(output.Contains('\u001b'), "no color codes outside a terminal");
            }
            finally
            {
                TestTemp.TryDelete(directory);
            }
        }

        private static async Task NeverKilledAsync(CancellationToken ct)
        {
            const int noSuchMigration = 999999;
            const string neverKilled = "The Admiral was never killed: it did not print \"applying migration v999999:\". ";
            string directory = TestTemp.NewDirectory("neverkilled");
            try
            {
                using IsolatedTestDatabase database = await IsolatedTestDatabase.CreateAsync("neverkilled", directory, ct).ConfigureAwait(false);
                ArmadaSettings settings = SettingsFor(database, directory);
                string ready = await FailureAsync(settings, noSuchMigration, true).ConfigureAwait(false);
                AssertContains(neverKilled + "It got ready.", ready, "every migration ran and none was the chosen one");
                AssertContains("Admiral running on port " + settings.AdmiralPort, ready, "the error shows the output");

                await File.WriteAllTextAsync(settings.SettingsFilePath, "{ not json", ct).ConfigureAwait(false);
                AssertContains(neverKilled + "It exited by itself with code ", await FailureAsync(settings, noSuchMigration, false).ConfigureAwait(false), "it ended before any migration");
                string plain = await FailureAsync(settings, null, false).ConfigureAwait(false);
                AssertContains("The Admiral did not get ready. It exited by itself with code ", plain, "no kill was asked for");
                AssertFalse(plain.Contains("never killed", StringComparison.Ordinal), "so the error does not speak of one");
            }
            finally
            {
                TestTemp.TryDelete(directory);
            }
        }

        private static async Task<string> FailureAsync(ArmadaSettings settings, int? killAtVersion, bool save)
        {
            try
            {
                using UpgradeAdmiralProcess admiral = await UpgradeAdmiralProcess.StartAsync(settings, killAtVersion, save).ConfigureAwait(false);
            }
            catch (TimeoutException ex)
            {
                return ex.Message;
            }

            throw new AssertionException("the start was to fail, and did not");
        }

        private static ArmadaSettings SettingsFor(IsolatedTestDatabase database, string directory)
        {
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = directory, Database = database.Settings };
            settings.SettingsFilePath = Path.Combine(directory, "settings.json");
            settings.LogDirectory = Path.Combine(directory, "logs");
            settings.DocksDirectory = Path.Combine(directory, "docks");
            settings.ReposDirectory = Path.Combine(directory, "repos");
            settings.UsageCapture.Enabled = false;
            settings.Rest.Hostname = "127.0.0.1";
            if (database.Type == DatabaseTypeEnum.Sqlite) settings.DatabasePath = database.SqlitePath!;
            return settings;
        }

        #endregion
    }
}
