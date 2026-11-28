namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// API-key logins (ML-2.17, ML-2.18, ML-2.19): the host-side key write (owner-only, atomic, preview only, Codex auth.json),
    /// the launch reading the key from the login directory and setting only that harness's variable (never an argument or
    /// the mission log), rotation applying at the next launch, idle-only rotation, the Harbor message carrying no key in
    /// its description, and request history redaction of the write-only input.
    /// </summary>
    public sealed class RuntimeLoginApiKeySuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("write_returns_preview_only", "Writing a key creates the directory owner-only and returns only the preview", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-apikey-write");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = RuntimeLoginTestKit.PlannerUnder(root);
                    RuntimeLoginSecretWriter writer = new RuntimeLoginSecretWriter(planner, new RuntimeLoginLeases());
                    string directory = Path.Combine(root, "logins", "claude-key");
                    RuntimeLoginSecretWriteResult result = writer.Write(AgentRuntimeEnum.ClaudeCode, "rlg_key1", directory, "  sk-test-value-1234  ");
                    AssertEqual("1234", result.ApiKeyPreview);
                    AssertEqual(Path.GetFullPath(directory), result.ResolvedDirectory);
                    AssertNull(result.Warning, "owner-only");
                    string keyFile = planner.ApiKeyFilePath(result.ResolvedDirectory);
                    AssertEqual("sk-test-value-1234", File.ReadAllText(keyFile), "trimmed key stored");
                    if (!OperatingSystem.IsWindows())
                        AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(keyFile), "0600");
                    AssertFalse(File.Exists(Path.Combine(result.ResolvedDirectory, "auth.json")), "only Codex gets auth.json");

                    RuntimeLoginSecretWriteResult removed = writer.Write(AgentRuntimeEnum.ClaudeCode, "rlg_key1", directory, null);
                    AssertNull(removed.ApiKeyPreview);
                    AssertFalse(File.Exists(keyFile), "null removes the key");
                    AssertThrows<ArgumentException>(() => writer.Write(AgentRuntimeEnum.ClaudeCode, "rlg_key1", directory, "two\nlines"), "single line");
                    AssertThrows<ArgumentException>(() => writer.Write(AgentRuntimeEnum.ClaudeCode, "rlg_key1", directory, "   "), "empty");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("codex_key_removal_clears_auth_json", "ML-13.7: removing a Codex key deletes the key file and Codex's API-key auth.json; a subscription auth.json with tokens is kept", TestTags.Negative, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-apikey-remove");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = RuntimeLoginTestKit.PlannerUnder(root);
                    RuntimeLoginSecretWriter writer = new RuntimeLoginSecretWriter(planner, new RuntimeLoginLeases());
                    string directory = Path.Combine(root, "codex");
                    writer.Write(AgentRuntimeEnum.Codex, "rlg_remove", directory, "sk-codex-remove-9876");
                    writer.Write(AgentRuntimeEnum.Codex, "rlg_remove", directory, null);
                    AssertFalse(File.Exists(planner.ApiKeyFilePath(directory)), "the key file is gone");
                    AssertFalse(File.Exists(Path.Combine(directory, "auth.json")), "the API-key auth.json is gone");

                    string subscription = "{\"tokens\":{\"id_token\":\"x\"}}";
                    File.WriteAllText(Path.Combine(directory, "auth.json"), subscription);
                    writer.Write(AgentRuntimeEnum.Codex, "rlg_remove", directory, null);
                    AssertEqual(subscription, File.ReadAllText(Path.Combine(directory, "auth.json")), "a subscription sign-in is left alone");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("codex_auth_json", "A Codex key is also written in Codex's own auth.json API-key form", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-apikey-codex");
                try
                {
                    RuntimeLoginSecretWriter writer = new RuntimeLoginSecretWriter(RuntimeLoginTestKit.PlannerUnder(root), new RuntimeLoginLeases());
                    RuntimeLoginSecretWriteResult result = writer.Write(AgentRuntimeEnum.Codex, "rlg_codex", Path.Combine(root, "codex"), "sk-codex-abcd");
                    CodexApiKeyAuthFile? auth = JsonSerializer.Deserialize<CodexApiKeyAuthFile>(File.ReadAllText(Path.Combine(result.ResolvedDirectory, "auth.json")));
                    AssertEqual("sk-codex-abcd", auth?.OpenAiApiKey);
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("rotation_needs_idle_login", "Rotating a key while the login is leased on this host is refused with the login named", TestTags.Negative, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-apikey-busy");
                RuntimeLoginLeases leases = new RuntimeLoginLeases();
                try
                {
                    RuntimeLoginSecretWriter writer = new RuntimeLoginSecretWriter(RuntimeLoginTestKit.PlannerUnder(root), leases);
                    Task<IDisposable> shared = leases.AcquireSharedAsync("rlg_busy", ct);
                    using (IDisposable lease = shared.GetAwaiter().GetResult())
                    {
                        RuntimeLoginBusyException? busy = null;
                        try { writer.Write(AgentRuntimeEnum.Gemini, "rlg_busy", Path.Combine(root, "gemini"), "key-1234"); }
                        catch (RuntimeLoginBusyException ex) { busy = ex; }
                        AssertNotNull(busy, "refused while a launch holds the login");
                        AssertEqual("rlg_busy", busy!.LoginId);
                    }
                    writer.Write(AgentRuntimeEnum.Gemini, "rlg_busy", Path.Combine(root, "gemini"), "key-1234");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("launch_sets_only_key_variable", "An API-key launch sets only that harness's key variable, never an argument or the log, and a rotation applies at the next launch", TestTags.Process, async ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-apikey-launch");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = RuntimeLoginTestKit.PlannerUnder(root);
                    RuntimeLoginLeases leases = new RuntimeLoginLeases();
                    RuntimeLoginSecretWriter writer = new RuntimeLoginSecretWriter(planner, leases);
                    Dictionary<AgentRuntimeEnum, string> variables = new RuntimeLoginLaunchSettings().ApiKeyVariables;
                    foreach (KeyValuePair<AgentRuntimeEnum, string> pair in variables)
                    {
                        RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, pair.Key, RuntimeLoginModeEnum.ApiKey);
                        string first = "sk-first-" + Guid.NewGuid().ToString("N");
                        writer.Write(pair.Key, login.Id, login.ConfigDirectory!, first);
                        string log = Path.Combine(root, "mission-" + pair.Key + ".log");
                        EnvironmentEchoRecord record = await RuntimeLoginTestKit.LaunchAsync(root, pair.Key, login, planner, leases, null, false, log, ct).ConfigureAwait(false);
                        AssertEqual(first, record.Get(pair.Value), pair.Key + " key variable");
                        foreach (string other in variables.Values.Distinct().Where(v => v != pair.Value))
                            AssertNull(record.Get(other), pair.Key + " must not receive " + other);
                        AssertFalse(record.Arguments.Any(a => a.Contains(first)), pair.Key + " key never on the command line");
                        AssertFalse(File.ReadAllText(log).Contains(first), pair.Key + " key never in the mission log");

                        string second = "sk-second-" + Guid.NewGuid().ToString("N");
                        writer.Write(pair.Key, login.Id, login.ConfigDirectory!, second);
                        EnvironmentEchoRecord rotated = await RuntimeLoginTestKit.LaunchAsync(root, pair.Key, login, planner, leases, null, false, null, ct).ConfigureAwait(false);
                        AssertEqual(second, rotated.Get(pair.Value), pair.Key + " rotation applies at the next launch");
                    }
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("missing_key_refused", "An API-key login without a stored key, or for a harness without a key variable, fails the launch", TestTags.Negative, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-apikey-missing");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = RuntimeLoginTestKit.PlannerUnder(root);
                    AssertThrows<RuntimeLoginUnavailableException>(() => planner.Plan(AgentRuntimeEnum.ClaudeCode, RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.ApiKey)), "no key file");
                    RuntimeLogin openCode = RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.OpenCode, RuntimeLoginModeEnum.ApiKey);
                    File.WriteAllText(planner.ApiKeyFilePath(openCode.ConfigDirectory!), "key");
                    AssertThrows<RuntimeLoginUnavailableException>(() => planner.Plan(AgentRuntimeEnum.OpenCode, openCode), "OpenCode has no default key variable");
                    RuntimeLogin empty = RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.Gemini, RuntimeLoginModeEnum.ApiKey);
                    File.WriteAllText(planner.ApiKeyFilePath(empty.ConfigDirectory!), "  \n");
                    AssertThrows<RuntimeLoginUnavailableException>(() => planner.Plan(AgentRuntimeEnum.Gemini, empty), "empty key file");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("plan_marks_key_sensitive", "The plan marks the key variable sensitive and its description omits values", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-apikey-describe");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = RuntimeLoginTestKit.PlannerUnder(root);
                    RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.ApiKey);
                    File.WriteAllText(planner.ApiKeyFilePath(login.ConfigDirectory!), "sk-describe-9876");
                    RuntimeLoginLaunchPlan plan = planner.Plan(AgentRuntimeEnum.ClaudeCode, login);
                    AssertEqual("ANTHROPIC_API_KEY", plan.SensitiveVariables.Single());
                    AssertFalse(plan.ToString().Contains("sk-describe-9876"), "the description never carries the key");
                    AssertEqual(planner.Plan(AgentRuntimeEnum.ClaudeCode, login).ConfigDirectory, plan.EnvironmentOverrides["CLAUDE_CONFIG_DIR"], "an API-key login still gets its own directory");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("harbor_set_secret_message", "The Harbor set-secret message round-trips, its description and result carry no key, and the handler writes on the host", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-apikey-harbor");
                try
                {
                    HarborRuntimeLoginSetSecretRequest request = new HarborRuntimeLoginSetSecretRequest
                    {
                        RequestId = "req1", LoginId = "rlg_h", Runtime = "Gemini", ConfigDirectory = Path.Combine(root, "gemini"), ApiKey = "gm-key-5678"
                    };
                    string json = JsonSerializer.Serialize<HarborMessage>(request);
                    AssertContains("\"type\":\"runtimeLoginSetSecret\"", json);
                    HarborRuntimeLoginSetSecretRequest? back = JsonSerializer.Deserialize<HarborMessage>(json) as HarborRuntimeLoginSetSecretRequest;
                    AssertNotNull(back, "polymorphic round trip");
                    AssertFalse(back!.ToString().Contains("gm-key-5678"), "the description omits the key");

                    RuntimeLoginSecretWriter writer = new RuntimeLoginSecretWriter(RuntimeLoginTestKit.PlannerUnder(root), new RuntimeLoginLeases());
                    HarborRuntimeLoginSetSecretResult result = writer.Handle(back);
                    AssertTrue(result.Success, result.Error ?? "");
                    AssertEqual("5678", result.ApiKeyPreview);
                    AssertEqual("req1", result.RequestId);
                    string resultJson = JsonSerializer.Serialize<HarborMessage>(result);
                    AssertFalse(resultJson.Contains("gm-key-5678"), "the result never carries the key");
                    AssertContains("\"type\":\"runtimeLoginSetSecretResult\"", resultJson);

                    HarborRuntimeLoginSetSecretResult unknown = writer.Handle(new HarborRuntimeLoginSetSecretRequest { RequestId = "req2", LoginId = "rlg_h", Runtime = "Nope", ConfigDirectory = root, ApiKey = "x-key" });
                    AssertFalse(unknown.Success);
                    AssertFalse((unknown.Error ?? "").Contains("x-key"), "errors never carry the key");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("request_history_redacts_api_key", "Request history redacts a runtime login's write-only apiKey input", TestTags.Positive, ct =>
            {
                AssertTrue(RequestHistoryCaptureService.IsSensitiveKey("apiKey"), "apiKey is a sensitive body key");
                RuntimeLogin login = new RuntimeLogin { ApiKeyInput = "sk-never-serialized" };
                string json = JsonSerializer.Serialize(login);
                AssertFalse(json.Contains("sk-never-serialized"), "the write-only input is never serialized");
                AssertEqual("sk-never-serialized", login.TakeApiKeyInput());
                return Task.CompletedTask;
            }));

            cases.Add(Case("use_guard_lists_running_missions", "Idle-only operations are refused with the running mission ids (409 data)", TestTags.Negative, ct =>
            {
                Captain bound = new Captain("bound") { LoginId = "rlg_guard" };
                Captain other = new Captain("other") { LoginId = "rlg_other" };
                Mission running = new Mission { CaptainId = bound.Id, Status = MissionStatusEnum.InProgress };
                Mission done = new Mission { CaptainId = bound.Id, Status = MissionStatusEnum.Complete };
                Mission elsewhere = new Mission { CaptainId = other.Id, Status = MissionStatusEnum.InProgress };
                List<Captain> captains = new List<Captain> { bound, other };
                List<Mission> missions = new List<Mission> { running, done, elsewhere };
                AssertEqual(running.Id, RuntimeLoginUseGuard.RunningMissionIds("rlg_guard", captains, missions).Single());
                RuntimeLoginBusyException? busy = null;
                try { RuntimeLoginUseGuard.EnsureIdle("rlg_guard", "delete", captains, missions); }
                catch (RuntimeLoginBusyException ex) { busy = ex; }
                AssertNotNull(busy);
                AssertEqual(running.Id, busy!.RunningMissionIds.Single());
                AssertContains(running.Id, busy.Message);
                RuntimeLoginUseGuard.EnsureIdle("rlg_guard", "delete", captains, new List<Mission> { done });
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.RuntimeLoginApiKey",
                displayName: "Runtime Login API Keys",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.RuntimeLoginApiKey",
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
