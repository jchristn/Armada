namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json.Nodes;
    using System.Threading;
    using Armada.Core.Enums;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The RuntimeLogins settings group over REST (ML-7.x): GET then PUT of the group is lossless, ApiKeyVariables keys
    /// travel as the exact AgentRuntimeEnum names, and a PUT that sends some RuntimeLogins members (or some Launch
    /// members) changes only those, the way the UsageSelection group does. Runs a private Admiral so the shared fixture's
    /// settings are never changed.
    /// </summary>
    public sealed class RuntimeLoginSettingsApiSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.RuntimeLoginSettingsApi";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: "get_put_round_trip_is_lossless",
                displayName: "GET settings then PUT its RuntimeLogins back unchanged keeps every ApiKeyVariables entry under its exact runtime name",
                executeAsync: async (CancellationToken ct) =>
                {
                    string dataDir = TestTemp.NewDirectory("runtime_login_settings_api");
                    DatabaseSettings db = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDir, "armada.db") };
                    using (InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDir, db).ConfigureAwait(false))
                    {
                        Dictionary<AgentRuntimeEnum, string> expected = new Dictionary<AgentRuntimeEnum, string>(server.Settings.RuntimeLogins.Launch.ApiKeyVariables);
                        AssertTrue(expected.Count >= 5, "the defaults name a key variable per harness");

                        JsonNode logins = await ReadRuntimeLoginsAsync(server.Client, ct).ConfigureAwait(false);
                        JsonObject variables = Member(Member(logins, "launch"), "apiKeyVariables").AsObject();
                        foreach (KeyValuePair<AgentRuntimeEnum, string> entry in expected)
                            AssertTrue(variables.ContainsKey(entry.Key.ToString()), "GET names the key variable of " + entry.Key + " by its exact runtime name: " + variables.ToJsonString());

                        string body = "{\"RuntimeLogins\":" + logins.ToJsonString() + "}";
                        using (HttpResponseMessage put = await server.Client.PutAsync("/api/v1/settings", new StringContent(body, Encoding.UTF8, "application/json"), ct).ConfigureAwait(false))
                            AssertStatusCode(HttpStatusCode.OK, put, "PUT the group back");
                        AssertEqual(expected.Count, server.Settings.RuntimeLogins.Launch.ApiKeyVariables.Count, "no entry lost");
                        foreach (KeyValuePair<AgentRuntimeEnum, string> entry in expected)
                            AssertEqual(entry.Value, server.Settings.RuntimeLogins.Launch.ApiKeyVariables[entry.Key], entry.Key + " kept");

                        // A client that kept the older camelCase keys still round-trips.
                        string camel = "{\"RuntimeLogins\":{\"Launch\":{\"ApiKeyVariables\":{\"claudeCode\":\"ANTHROPIC_API_KEY\",\"openCode\":\"OPENCODE_EXAMPLE_KEY\"}}}}";
                        using (HttpResponseMessage put = await server.Client.PutAsync("/api/v1/settings", new StringContent(camel, Encoding.UTF8, "application/json"), ct).ConfigureAwait(false))
                            AssertStatusCode(HttpStatusCode.OK, put, "camelCase runtime keys are accepted");
                        AssertEqual("OPENCODE_EXAMPLE_KEY", server.Settings.RuntimeLogins.Launch.ApiKeyVariables[AgentRuntimeEnum.OpenCode], "camelCase key read");
                        AssertEqual(2, server.Settings.RuntimeLogins.Launch.ApiKeyVariables.Count, "a sent ApiKeyVariables map replaces the map");
                    }
                },
                tags: new List<string> { TestTags.EndToEnd }));

            cases.Add(new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: "partial_update_keeps_omitted_members",
                displayName: "A PUT that sends one RuntimeLogins member (or one Launch member) changes only it; omitted members keep their current values",
                executeAsync: async (CancellationToken ct) =>
                {
                    string dataDir = TestTemp.NewDirectory("runtime_login_settings_patch");
                    DatabaseSettings db = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDir, "armada.db") };
                    using (InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDir, db).ConfigureAwait(false))
                    {
                        string managedRoot = server.Settings.RuntimeLogins.ManagedRoot;
                        using (HttpResponseMessage first = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { RuntimeLogins = new { ProbeTimeoutSeconds = 45, Launch = new { ApiKeyFileName = "example-key-file" } } }), ct).ConfigureAwait(false))
                            AssertStatusCode(HttpStatusCode.OK, first, "first partial PUT");
                        using (HttpResponseMessage second = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { RuntimeLogins = new { VerifyIntervalMinutes = 120 } }), ct).ConfigureAwait(false))
                            AssertStatusCode(HttpStatusCode.OK, second, "second partial PUT");

                        RuntimeLoginSettings now = server.Settings.RuntimeLogins;
                        AssertEqual(120, now.VerifyIntervalMinutes, "sent member applied");
                        AssertEqual(45, now.ProbeTimeoutSeconds, "omitted member kept");
                        AssertEqual("example-key-file", now.Launch.ApiKeyFileName, "omitted Launch member kept");
                        AssertEqual(managedRoot, now.ManagedRoot, "the test server's temp managed root is kept");
                        AssertEqual("ANTHROPIC_API_KEY", now.Launch.ApiKeyVariables[AgentRuntimeEnum.ClaudeCode], "omitted map kept");
                        AssertFalse(now.VerificationEnabled, "the test server's verification switch is kept");

                        using (HttpResponseMessage clamped = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { RuntimeLogins = new { RenewalLeadMinutes = 9999 } }), ct).ConfigureAwait(false))
                            AssertStatusCode(HttpStatusCode.OK, clamped, "out-of-range numbers clamp");
                        AssertEqual(240, server.Settings.RuntimeLogins.RenewalLeadMinutes, "clamped to 240");
                        using (HttpResponseMessage bad = await server.Client.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { RuntimeLogins = new { AntigravityMinimumVersion = "not-a-version", VerifyIntervalMinutes = 30 } }), ct).ConfigureAwait(false))
                            AssertStatusCode(HttpStatusCode.BadRequest, bad, "an invalid version is refused: " + await bad.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                        AssertEqual(120, server.Settings.RuntimeLogins.VerifyIntervalMinutes, "a refused PUT changes nothing");
                    }
                },
                tags: new List<string> { TestTags.EndToEnd }));

            return new TestSuiteDescriptor(SuiteId, "RuntimeLogins settings: lossless round trip and partial update", cases);
        }

        private static async System.Threading.Tasks.Task<JsonNode> ReadRuntimeLoginsAsync(HttpClient client, CancellationToken token)
        {
            using HttpResponseMessage get = await client.GetAsync("/api/v1/settings", token).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, get, "GET settings");
            JsonNode root = JsonNode.Parse(await get.Content.ReadAsStringAsync(token).ConfigureAwait(false)) ?? throw new InvalidOperationException("empty settings body");
            return Member(root, "runtimeLogins");
        }

        private static JsonNode Member(JsonNode node, string name)
        {
            KeyValuePair<string, JsonNode?> found = node.AsObject().FirstOrDefault(p => String.Equals(p.Key, name, StringComparison.OrdinalIgnoreCase));
            return found.Value ?? throw new InvalidOperationException("settings JSON has no '" + name + "' member: " + node.ToJsonString());
        }
    }
}
