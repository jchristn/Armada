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
    /// An Admiral whose standard output is not a terminal (Docker, systemd, launchd) still prints its log lines there.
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
                new TestCaseDescriptor(SuiteId, "redirected_output_has_log_lines", "An Admiral with redirected output prints its log lines, without color codes", RedirectedAsync,
                    tags: new List<string> { TestTags.Positive, TestTags.EndToEnd })
            });
        }

        #endregion

        #region Private-Methods

        private static async Task RedirectedAsync(CancellationToken ct)
        {
            string directory = TestTemp.NewDirectory("consolelog");
            try
            {
                using IsolatedTestDatabase database = await IsolatedTestDatabase.CreateAsync("consolelog", directory, ct).ConfigureAwait(false);
                ArmadaSettings settings = new ArmadaSettings { DataDirectory = directory, Database = database.Settings };
                settings.SettingsFilePath = Path.Combine(directory, "settings.json");
                settings.LogDirectory = Path.Combine(directory, "logs");
                settings.DocksDirectory = Path.Combine(directory, "docks");
                settings.ReposDirectory = Path.Combine(directory, "repos");
                settings.UsageCapture.Enabled = false;
                settings.Rest.Hostname = "127.0.0.1";
                if (database.Type == DatabaseTypeEnum.Sqlite) settings.DatabasePath = database.SqlitePath!;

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

        #endregion
    }
}
