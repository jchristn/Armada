namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Retention settings over REST (V1 readiness W3.4): GET /api/v1/settings returns the Retention group with its
    /// defaults, and PUT replaces it, clamps out-of-range values, applies it live, and persists it to the server's
    /// settings file. Runs a private Admiral so the shared fixture's settings are never changed.
    /// </summary>
    public sealed class RetentionSettingsApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.RetentionSettingsApi";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the Retention Settings API suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: "get_put_retention_settings",
                displayName: "GET returns retention defaults; PUT replaces, clamps, applies live, and persists",
                executeAsync: async (CancellationToken ct) =>
                {
                    string dataDir = TestTemp.NewDirectory("retention_api");
                    DatabaseSettings db = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDir, "armada.db") };
                    using (InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDir, db).ConfigureAwait(false))
                    {
                        HttpResponseMessage get = await server.Client.GetAsync("/api/v1/settings", ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.OK, get, "GET settings");
                        RetentionSettingsEnvelope before = await JsonHelper.DeserializeAsync<RetentionSettingsEnvelope>(get).ConfigureAwait(false);
                        AssertNotNull(before.Retention, "Retention group returned");
                        AssertEqual(90, before.Retention!.ConversationArchiveAfterDays, "archive default");
                        AssertTrue(before.A2A!.Enabled, "the A2A group is returned (AG-4.28)");
                        AssertEqual(server.Settings.A2A.PreviousKeyDays, before.A2A.PreviousKeyDays, "as the server runs with it");
                        AssertEqual(0, before.Retention.ConversationDeleteAfterDays, "delete default");
                        AssertEqual(30, before.Retention.JobRetentionDays, "jobs default");
                        AssertEqual(90, before.Retention.ImportBatchRetentionDays, "imports default");

                        HttpResponseMessage put = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new
                        {
                            Retention = new { ConversationArchiveAfterDays = 30, ConversationDeleteAfterDays = 99999, JobRetentionDays = -5 }
                        }), ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.OK, put, "PUT settings");
                        RetentionSettingsEnvelope after = await JsonHelper.DeserializeAsync<RetentionSettingsEnvelope>(put).ConfigureAwait(false);
                        AssertEqual(30, after.Retention!.ConversationArchiveAfterDays, "archive updated");
                        AssertEqual(3650, after.Retention.ConversationDeleteAfterDays, "delete clamped to 3650");
                        AssertEqual(0, after.Retention.JobRetentionDays, "negative clamped to 0 (never)");
                        AssertEqual(90, after.Retention.ImportBatchRetentionDays, "omitted field takes its default");

                        AssertEqual(30, server.Settings.Retention.ConversationArchiveAfterDays, "applied live to the running server");
                        AssertEqual(90, after.Retention.AgentAuditRetentionDays, "audit default");
                        using (HttpResponseMessage audit = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { Retention = new { ConversationArchiveAfterDays = 30, ConversationDeleteAfterDays = 3650, AgentAuditRetentionDays = 365 } }), ct).ConfigureAwait(false)) AssertStatusCode(HttpStatusCode.OK, audit, "audit retention");
                        using (HttpResponseMessage older = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { Retention = new { ConversationArchiveAfterDays = 30, ConversationDeleteAfterDays = 3650 } }), ct).ConfigureAwait(false)) AssertStatusCode(HttpStatusCode.OK, older, "a client without the field");
                        AssertEqual(365, server.Settings.Retention.AgentAuditRetentionDays, "a client that does not know the field leaves it");
                        using (HttpResponseMessage desk = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { Retention = new { ConversationArchiveAfterDays = 30, ConversationDeleteAfterDays = 3650, InboxItemRetentionDays = 11, WakeRetentionDays = 12, TriggerFireRetentionDays = 13, NotificationDeliveryRetentionDays = 14, ReportArchiveAfterDays = 15, ReportDeleteAfterDays = 16 } }), ct).ConfigureAwait(false)) AssertStatusCode(HttpStatusCode.OK, desk, "the fields 2.0.0 added");
                        using (HttpResponseMessage older = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { Retention = new { ConversationArchiveAfterDays = 30, ConversationDeleteAfterDays = 3650 } }), ct).ConfigureAwait(false)) AssertStatusCode(HttpStatusCode.OK, older, "a 1.x client saves");
                        RetentionSettings stored = server.Settings.Retention;
                        AssertEqual("11,12,13,14,15,16", String.Join(",", stored.InboxItemRetentionDays, stored.WakeRetentionDays, stored.TriggerFireRetentionDays, stored.NotificationDeliveryRetentionDays, stored.ReportArchiveAfterDays, stored.ReportDeleteAfterDays), "a 1.x client leaves every field it does not know");
                        using (HttpResponseMessage keepHistory = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { DataRetentionDays = 60, RequestHistoryRetentionDays = 60 }), ct).ConfigureAwait(false)) AssertStatusCode(HttpStatusCode.OK, keepHistory, "historical chart retention");
                        AssertEqual(60, server.Settings.DataRetentionDays, "mission history retained");
                        AssertEqual(60, server.Settings.RequestHistoryRetentionDays, "API history retained");
                        using (HttpResponseMessage invalidRetention = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { DataRetentionDays = -1, RequestHistoryRetentionDays = 120 }), ct).ConfigureAwait(false)) AssertStatusCode(HttpStatusCode.BadRequest, invalidRetention, "invalid retention rejected before mutation");
                        AssertEqual(60, server.Settings.RequestHistoryRetentionDays, "rejected update leaves retention unchanged");

                        string settingsFile = Path.Combine(dataDir, "settings.json");
                        AssertTrue(File.Exists(settingsFile), "persisted to the server's settings file");
                        ArmadaSettings reloaded = await ArmadaSettings.LoadAsync(settingsFile).ConfigureAwait(false);
                        AssertEqual(30, reloaded.Retention.ConversationArchiveAfterDays, "persisted archive days");
                        AssertEqual(60, reloaded.DataRetentionDays, "persisted mission history retention");
                        AssertEqual(60, reloaded.RequestHistoryRetentionDays, "persisted API history retention");
                        AssertEqual(3650, reloaded.Retention.ConversationDeleteAfterDays, "persisted delete days");

                        HttpResponseMessage untouched = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { MaxCaptains = 3 }), ct).ConfigureAwait(false);
                        RetentionSettingsEnvelope kept = await JsonHelper.DeserializeAsync<RetentionSettingsEnvelope>(untouched).ConfigureAwait(false);
                        AssertEqual(30, kept.Retention!.ConversationArchiveAfterDays, "a PUT without Retention leaves it unchanged");
                    }
                },
                tags: new List<string> { TestTags.Positive, TestTags.EndToEnd }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Retention Settings API",
                cases: cases);
        }

        #endregion
    }
}
