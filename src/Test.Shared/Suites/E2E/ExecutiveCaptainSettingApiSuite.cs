namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The captains for conversations and disputes over REST: a partial update keeps what it does not send, a wrong entry is
    /// refused and saves nothing, and the response warns while nobody matches. Runs a private Admiral.
    /// </summary>
    public sealed class ExecutiveCaptainSettingApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.ExecutiveCaptainSettingApi";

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
                caseId: "save_keep_refuse_and_warn",
                displayName: "The list is saved and kept by partial updates, wrong entries are refused, and a list that matches nobody is saved with a warning",
                executeAsync: async (CancellationToken ct) =>
                {
                    string dataDir = TestTemp.NewDirectory("executive_captain_settings_api");
                    DatabaseSettings db = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDir, "armada.db") };
                    using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDir, db).ConfigureAwait(false);

                    server.Settings.Executives.ResumeSessions = true;
                    SettingsData saved = await PutAsync(server, "{\"Executives\":{\"HistoryTurns\":44,\"CaptainPriorities\":[{\"Runtime\":\"Codex\"},{\"Runtime\":\"ClaudeCode\",\"Model\":\"opus\"}]}}", ct).ConfigureAwait(false);
                    AssertEqual("Codex,ClaudeCode", Runtimes(saved.Executives!), "saved in order");
                    AssertEqual(EmployeePriorityExhaustionEnum.Wait, saved.Executives!.PriorityExhaustion, "the default");
                    AssertTrue(saved.Executives.ResumeSessions, "a field that was not sent is kept");
                    AssertContains("No active captain", saved.ExecutiveCaptainsWarning!, "nobody matches, and it is saved all the same");

                    SettingsData partial = await PutAsync(server, "{\"Executives\":{\"TurnTimeoutMinutes\":30}}", ct).ConfigureAwait(false);
                    AssertEqual("Codex,ClaudeCode 44 30", Runtimes(partial.Executives!) + " " + partial.Executives!.HistoryTurns + " " + partial.Executives.TurnTimeoutMinutes, "a partial update keeps the list");
                    await PutAsync(server, "{\"MaxCaptains\":7}", ct).ConfigureAwait(false);
                    ArmadaSettings file = await ArmadaSettings.LoadAsync(server.Settings.EffectiveSettingsFilePath).ConfigureAwait(false);
                    AssertEqual("Codex,ClaudeCode", Runtimes(file.Executives), "and it is in the file");

                    foreach (string wrong in new[]
                    {
                        "{\"CaptainPriorities\":[{}]}", "{\"CaptainPriorities\":[null]}", "{\"CaptainPriorities\":[{\"CaptainId\":\"cpt_nobody\"}]}", "{\"CaptainPriorities\":[{\"LoginId\":\"rlg_nobody\"}]}",
                        "{\"CaptainPriorities\":[{\"Runtime\":\"NoSuchRuntime\"}]}", "{\"PriorityExhaustion\":\"Sometimes\"}", "{\"PriorityExhaustion\":9}"
                    })
                        await RefusedAsync(server, wrong, ct).ConfigureAwait(false);

                    server.Settings.HostedMode = true;
                    string hosted = await RefusedAsync(server, "{\"CaptainPriorities\":[{\"CaptainId\":\"cpt_nobody\"}]}", ct).ConfigureAwait(false);
                    AssertContains("belong to one tenant", hosted);
                    server.Settings.HostedMode = false;

                    await server.Server.Database.Captains.CreateAsync(new Captain("answers", AgentRuntimeEnum.Codex) { TenantId = Constants.DefaultTenantId }, ct).ConfigureAwait(false);
                    AssertNull((await PutAsync(server, "{\"MaxCaptains\":8}", ct).ConfigureAwait(false)).ExecutiveCaptainsWarning, "no warning once a captain matches");
                    SettingsData cleared = await PutAsync(server, "{\"Executives\":{\"CaptainPriorities\":[],\"PriorityExhaustion\":\"UseEligibleCaptain\"}}", ct).ConfigureAwait(false);
                    AssertEqual("0 UseEligibleCaptain 44", cleared.Executives!.CaptainPriorities.Count + " " + cleared.Executives.PriorityExhaustion + " " + cleared.Executives.HistoryTurns, "an empty list clears it");
                },
                tags: new List<string> { TestTags.EndToEnd }));
            cases.Add(new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: "access_null_bounds_and_hosted",
                displayName: "Only a global administrator reads or changes the list, null keeps it, a list over the limit is refused, and a hosted Admiral saves runtimes and models",
                executeAsync: async (CancellationToken ct) =>
                {
                    string dataDir = TestTemp.NewDirectory("executive_captain_settings_access");
                    DatabaseSettings db = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDir, "armada.db") };
                    using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDir, db).ConfigureAwait(false);
                    await PutAsync(server, "{\"executives\":{\"captainPriorities\":[{\"runtime\":\"Codex\"},{\"runtime\":\"ClaudeCode\"}],\"priorityExhaustion\":\"UseEligibleCaptain\"}}", ct).ConfigureAwait(false);
                    const string kept = "Codex,ClaudeCode UseEligibleCaptain";
                    AssertEqual(kept, State(server.Settings.Executives), "saved with names in camel case");

                    E2ETenantUser tenant = await E2ETenantUser.CreateAsync(server.Client, "executive-captains-admin").ConfigureAwait(false);
                    using HttpClient tenantClient = tenant.CreateClient(server.BaseUrl);
                    using HttpClient anonymous = new HttpClient { BaseAddress = new Uri(server.BaseUrl) };
                    foreach ((HttpClient client, HttpStatusCode status) in new[] { (tenantClient, HttpStatusCode.Forbidden), (anonymous, HttpStatusCode.Unauthorized) })
                    {
                        using HttpResponseMessage read = await client.GetAsync("/api/v1/settings", ct).ConfigureAwait(false);
                        AssertStatusCode(status, read, "read");
                        using HttpResponseMessage write = await client.PutAsync("/api/v1/settings", new StringContent("{\"Executives\":{\"CaptainPriorities\":[]}}", Encoding.UTF8, "application/json"), ct).ConfigureAwait(false);
                        AssertStatusCode(status, write, "write");
                        AssertEqual(kept, State(server.Settings.Executives), "nothing changed");
                    }

                    foreach (string unchanged in new[] { "{\"Executives\":null}", "{\"Executives\":{}}", "{\"Executives\":{\"CaptainPriorities\":null}}" })
                        AssertEqual(kept, State((await PutAsync(server, unchanged, ct).ConfigureAwait(false)).Executives!), unchanged);
                    AssertEqual("Codex,ClaudeCode Wait", State((await PutAsync(server, "{\"Executives\":{\"PriorityExhaustion\":\"Wait\"}}", ct).ConfigureAwait(false)).Executives!), "the exhaustion alone");
                    AssertEqual(120, (await PutAsync(server, "{\"Executives\":{\"TurnTimeoutMinutes\":9999}}", ct).ConfigureAwait(false)).Executives!.TurnTimeoutMinutes, "a number is still clamped");

                    await RefusedAsync(server, "{\"CaptainPriorities\":[" + string.Join(",", Enumerable.Repeat("{\"Runtime\":\"Codex\"}", 257)) + "]}", ct).ConfigureAwait(false);
                    await RefusedAsync(server, "{\"CaptainPriorities\":[{\"Runtime\":\"Codex\",\"Model\":\" \"}]}", ct).ConfigureAwait(false);
                    await RefusedAsync(server, "{\"CaptainPriorities\":\"Codex\"}", ct).ConfigureAwait(false);
                    ArmadaSettings file = await ArmadaSettings.LoadAsync(server.Settings.EffectiveSettingsFilePath).ConfigureAwait(false);
                    AssertEqual("Codex,ClaudeCode Wait", State(file.Executives), "the file holds the last list that was accepted");

                    server.Settings.HostedMode = true;
                    try
                    {
                        AssertContains("must name a runtime or a model", await RefusedAsync(server, "{\"CaptainPriorities\":[{\"MinimumTier\":\"Premium\"}]}", ct).ConfigureAwait(false));
                        SettingsData hosted = await PutAsync(server, "{\"Executives\":{\"CaptainPriorities\":[{\"Model\":\"opus\"},{\"Runtime\":\"Codex\"}]}}", ct).ConfigureAwait(false);
                        AssertEqual("opus", hosted.Executives!.CaptainPriorities[0].Model, "a model is accepted");
                        AssertEqual(AgentRuntimeEnum.Codex, hosted.Executives.CaptainPriorities[1].Runtime, "and a runtime");
                    }
                    finally { server.Settings.HostedMode = false; }
                },
                tags: new List<string> { TestTags.EndToEnd }));
            return new TestSuiteDescriptor(SuiteId, "Captains for conversations and disputes over REST", cases);
        }

        #endregion

        #region Private-Methods

        private static string Runtimes(ExecutiveSettings settings)
        {
            return string.Join(",", settings.CaptainPriorities.Select(p => p.Runtime));
        }

        private static string State(ExecutiveSettings settings)
        {
            return Runtimes(settings) + " " + settings.PriorityExhaustion;
        }

        private static async Task<SettingsData> PutAsync(InProcessArmadaServer server, string body, CancellationToken token)
        {
            using HttpResponseMessage put = await server.Client.PutAsync("/api/v1/settings", new StringContent(body, Encoding.UTF8, "application/json"), token).ConfigureAwait(false);
            string text = await put.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, put, text);
            return JsonHelper.Deserialize<SettingsData>(text);
        }

        private static async Task<string> RefusedAsync(InProcessArmadaServer server, string group, CancellationToken token)
        {
            using HttpResponseMessage put = await server.Client.PutAsync("/api/v1/settings", new StringContent("{\"MaxCaptains\":99,\"Executives\":" + group + "}", Encoding.UTF8, "application/json"), token).ConfigureAwait(false);
            string text = await put.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.BadRequest, put, group + ": " + text);
            AssertEqual("Codex,ClaudeCode", Runtimes(server.Settings.Executives), "nothing of it is saved");
            AssertTrue(server.Settings.MaxCaptains != 99, "nor anything sent with it");
            return text;
        }

        #endregion
    }
}
