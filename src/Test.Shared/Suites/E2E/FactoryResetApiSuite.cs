namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Server.Responses;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// POST /api/v1/server/reset through a private SQLite Admiral: with a captain working it is refused and deletes nothing;
    /// otherwise the running Admiral reads a new database at once (the reset is not a file deleted under an open
    /// connection), the docks directory is emptied, the settings file stays, and the Admiral starts again on the new
    /// database.
    /// </summary>
    public sealed class FactoryResetApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.FactoryResetApi";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: "reset_reaches_the_open_database",
                displayName: "Factory reset: refused while a captain works; otherwise the running Admiral sees a new database and starts again on it",
                executeAsync: async (CancellationToken ct) =>
                {
                    string dataDir = TestTemp.NewDirectory("factory_reset_api");
                    DatabaseSettings dbSettings = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDir, "armada.db") };
                    using (InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDir, dbSettings).ConfigureAwait(false))
                    {
                        DatabaseDriver db = server.Server!.Database;
                        Fleet fleet = await db.Fleets.CreateAsync(new Fleet { Name = "reset-me" }, ct).ConfigureAwait(false);
                        string dockFile = Path.Combine(server.Settings.DocksDirectory, "dock.txt");
                        File.WriteAllText(dockFile, "dock");
                        File.WriteAllText(server.Settings.SettingsFilePath, File.Exists(server.Settings.SettingsFilePath) ? File.ReadAllText(server.Settings.SettingsFilePath) : "{}");

                        Captain captain = await db.Captains.CreateAsync(new Captain { Name = "busy", Runtime = AgentRuntimeEnum.Codex }, ct).ConfigureAwait(false);
                        await db.Captains.UpdateStateAsync(captain.Id, CaptainStateEnum.Working, ct).ConfigureAwait(false);
                        HttpResponseMessage busy = await server.Client.PostAsync("/api/v1/server/reset", null, ct).ConfigureAwait(false);
                        string busyText = await busy.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.Conflict, busy, "a captain is working (body: " + busyText + ")");
                        AssertContains(FactoryResetErrorDetail.WorkRunningCode, busyText);
                        AssertNotNull(await db.Fleets.ReadAsync(fleet.Id, ct).ConfigureAwait(false), "nothing was deleted");
                        AssertTrue(File.Exists(dockFile), "the docks were kept");
                        await db.Captains.UpdateStateAsync(captain.Id, CaptainStateEnum.Idle, ct).ConfigureAwait(false);

                        HttpResponseMessage reset = await server.Client.PostAsync("/api/v1/server/reset", null, ct).ConfigureAwait(false);
                        string resetText = await reset.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.OK, reset, "factory reset (body: " + resetText + ")");
                        ServerResetResult result = JsonHelper.Deserialize<ServerResetResult>(resetText);
                        AssertEqual("reset_complete", result.Status);
                        AssertContains("database", String.Join(",", result.Deleted));

                        AssertNull(await db.Fleets.ReadAsync(fleet.Id, ct).ConfigureAwait(false), "the running Admiral reads the new database");
                        AssertNull(await db.Captains.ReadAsync(captain.Id, ct).ConfigureAwait(false), "the captain is gone with it");
                        AssertTrue(File.Exists(dbSettings.Filename), "the database file was not deleted under the open connections");
                        AssertFalse(File.Exists(dockFile), "the docks were deleted");
                        AssertTrue(File.Exists(server.Settings.SettingsFilePath), "the settings file was kept");

                        server.Stop();
                        await server.StartAgainAsync().ConfigureAwait(false);
                        HttpResponseMessage fleets = await server.Client.GetAsync("/api/v1/fleets", ct).ConfigureAwait(false);
                        string fleetsText = await fleets.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.OK, fleets, "the Admiral starts again on the new database (body: " + fleetsText + ")");
                        AssertFalse(fleetsText.Contains("reset-me", StringComparison.Ordinal), "the old fleet is gone after the restart");
                    }
                },
                tags: new List<string> { TestTags.Negative, TestTags.EndToEnd }));

            return new TestSuiteDescriptor(SuiteId, "Factory Reset API", cases);
        }

        #endregion
    }
}
