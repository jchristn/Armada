namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Runtime logins in split mode (ML-2.7): the additive launch request fields, the <c>runtime-logins</c> capability,
    /// Harbor-side resolution in <see cref="LocalHarborJobRunner"/> against a fake harness, the typed error code for a
    /// login the Harbor cannot use, and the Admiral refusing to send a bound captain to a Harbor without the capability.
    /// </summary>
    public sealed class HarborRuntimeLoginsSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("launch_fields_additive", "Login fields round-trip, and a 1.5.0 launch without them reads as no login", TestTags.Positive, ct =>
            {
                HarborLaunchRequest request = new HarborLaunchRequest { JobId = "j1", Runtime = "Codex", LoginId = "rlg_a", LoginMode = "ConfigDirectory", LoginConfigDirectory = "~/.armada/logins/codex-a" };
                string json = JsonSerializer.Serialize<HarborMessage>(request);
                HarborLaunchRequest back = (HarborLaunchRequest)JsonSerializer.Deserialize<HarborMessage>(json)!;
                AssertEqual("rlg_a", back.LoginId);
                AssertEqual(RuntimeLoginModeEnum.ConfigDirectory, back.LoginModeType);
                AssertEqual("~/.armada/logins/codex-a", back.LoginConfigDirectory, "the path travels as the host wrote it");
                HarborLaunchRequest old = (HarborLaunchRequest)JsonSerializer.Deserialize<HarborMessage>("{\"type\":\"launch\",\"JobId\":\"j2\",\"Runtime\":\"Codex\"}")!;
                AssertNull(old.LoginId);
                AssertNull(old.LoginModeType);
                AssertNull(new HarborLaunchRequest { LoginMode = "Bogus" }.LoginModeType, "unknown mode reads as null");
                return Task.CompletedTask;
            }));

            cases.Add(Case("capability_advertised", "This build's Harbor advertises runtime-logins and an Admiral expects it", TestTags.Positive, ct =>
            {
                AssertEqual("runtime-logins", HarborCapabilityFlags.RuntimeLogins);
                AssertTrue(HarborCapabilityFlags.Advertised.Contains(HarborCapabilityFlags.RuntimeLogins));
                AssertTrue(HarborCapabilityFlags.All.Contains(HarborCapabilityFlags.RuntimeLogins));
                List<HarborCapability> advertised = new List<HarborCapability>();
                HarborCapabilityFlags.AddAdvertised(advertised);
                AssertTrue(HarborCapabilityFlags.Supports(advertised, HarborCapabilityFlags.RuntimeLogins));
                AssertTrue(HarborCapabilityFlags.Missing(new List<HarborCapability>()).Contains(HarborCapabilityFlags.RuntimeLogins), "a 1.5.0 Harbor lacks it");
                return Task.CompletedTask;
            }));

            cases.Add(Case("error_code_additive", "A Harbor error carries the runtime login code additively", TestTags.Positive, ct =>
            {
                HarborError error = new HarborError { JobId = "j1", Message = "no directory", Code = HarborError.RuntimeLoginUnavailableCode };
                HarborError back = (HarborError)JsonSerializer.Deserialize<HarborMessage>(JsonSerializer.Serialize<HarborMessage>(error))!;
                AssertEqual(HarborError.RuntimeLoginUnavailableCode, back.Code);
                HarborError old = (HarborError)JsonSerializer.Deserialize<HarborMessage>("{\"type\":\"error\",\"JobId\":\"j\",\"Message\":\"m\"}")!;
                AssertNull(old.Code);
                return Task.CompletedTask;
            }));

            cases.Add(Case("bind_harbor_request", "The Harbor binds the request's login to the runtime, clears it for a launch without one, and refuses an unknown mode", TestTags.Positive, ct =>
            {
                ClaudeCodeRuntime runtime = new ClaudeCodeRuntime(RuntimeLoginTestKit.QuietLogging());
                HarborLaunchRequest request = new HarborLaunchRequest { Runtime = "ClaudeCode", LoginId = "rlg_h", LoginMode = "ConfigDirectory", LoginConfigDirectory = "~/.armada/logins/c" };
                RuntimeLogin? login = RuntimeLoginBinding.BindHarborRequest(runtime, request, AgentRuntimeEnum.ClaudeCode);
                AssertEqual("rlg_h", runtime.Login?.Id);
                AssertEqual("~/.armada/logins/c", login?.ConfigDirectory);
                AssertNull(login?.HarborId, "on the Harbor the login is local");
                RuntimeLoginBinding.BindHarborRequest(runtime, new HarborLaunchRequest { Runtime = "ClaudeCode" }, AgentRuntimeEnum.ClaudeCode);
                AssertNull(runtime.Login, "cleared");
                AssertThrows<RuntimeLoginUnavailableException>(() => RuntimeLoginBinding.BindHarborRequest(runtime, new HarborLaunchRequest { LoginId = "rlg_h", LoginMode = "Nope" }, AgentRuntimeEnum.ClaudeCode));
                return Task.CompletedTask;
            }));

            cases.Add(Case("job_runner_applies_login", "LocalHarborJobRunner resolves the login directory on the Harbor host and launches the harness against it", TestTags.Process, async ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-harbor-login");
                try
                {
                    string record = Path.Combine(root, "record.txt");
                    string harness = EnvironmentEchoHarness.Write(Path.Combine(root, "bin"), "codex", record);
                    string loginDirectory = Path.Combine(root, "logins", "codex-a");
                    Directory.CreateDirectory(loginDirectory);
                    string work = Path.Combine(root, "work");
                    Directory.CreateDirectory(work);

                    AgentRuntimeFactory factory = new AgentRuntimeFactory(RuntimeLoginTestKit.QuietLogging());
                    factory.Override(AgentRuntimeEnum.Codex, () => new CodexRuntime(RuntimeLoginTestKit.QuietLogging()) { ExecutablePath = harness });
                    LocalHarborJobRunner runner = new LocalHarborJobRunner(RuntimeLoginTestKit.QuietLogging(), factory);
                    HarborLaunchRequest request = new HarborLaunchRequest
                    {
                        JobId = "job-" + Guid.NewGuid().ToString("N"),
                        Runtime = "Codex",
                        WorkingDirectory = work,
                        Prompt = "say hi",
                        LoginId = "rlg_harbor_codex",
                        LoginMode = "ConfigDirectory",
                        LoginConfigDirectory = loginDirectory + Path.DirectorySeparatorChar
                    };
                    TaskCompletionSource<int> exited = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
                    await runner.StartAsync(request, null, pid => { }, (stream, data) => { }, code => exited.TrySetResult(code), ct).ConfigureAwait(false);
                    AssertTrue(await Task.WhenAny(exited.Task, Task.Delay(30000, ct)).ConfigureAwait(false) == exited.Task, "the harness exited");
                    EnvironmentEchoRecord echo = await EnvironmentEchoHarness.ReadAsync(record, ct).ConfigureAwait(false);
                    AssertEqual(Path.GetFullPath(loginDirectory), echo.Get("CODEX_HOME"), "CODEX_HOME is the login directory resolved on the Harbor");

                    HarborLaunchRequest missing = new HarborLaunchRequest
                    {
                        JobId = "job-" + Guid.NewGuid().ToString("N"),
                        Runtime = "Codex",
                        WorkingDirectory = work,
                        Prompt = "say hi",
                        LoginId = "rlg_harbor_missing",
                        LoginMode = "ConfigDirectory",
                        LoginConfigDirectory = Path.Combine(root, "logins", "gone")
                    };
                    await AssertThrowsAsync<RuntimeLoginUnavailableException>(() => runner.StartAsync(missing, null, pid => { }, (stream, data) => { }, code => { }, ct), "a missing directory is a typed refusal on the Harbor").ConfigureAwait(false);
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("admiral_refuses_harbor_without_capability", "A bound captain is never sent to a Harbor that lacks runtime-logins; a host default login still is", TestTags.Negative, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                HarborConnectionManager manager = new HarborConnectionManager(new HarborService(testDb.Driver, RuntimeLoginTestKit.QuietLogging()), RuntimeLoginTestKit.QuietLogging(), null);
                RemoteAgentRuntime runtime = new RemoteAgentRuntime(manager, "hbr_old", AgentRuntimeEnum.ClaudeCode);
                RuntimeLoginBinding.Bind(runtime, null, new RuntimeLogin { Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = "hbr_old", ConfigDirectory = "~/.armada/logins/a" });
                RuntimeLoginUnavailableException? refused = null;
                try { await runtime.StartAsync("/work", "hi", token: ct).ConfigureAwait(false); }
                catch (RuntimeLoginUnavailableException ex) { refused = ex; }
                AssertNotNull(refused, "refused before anything is sent");
                AssertContains(HarborCapabilityFlags.RuntimeLogins, refused!.Message);
                AssertThrows<RuntimeLoginUnavailableException>(() => RuntimeLoginBinding.Bind(runtime, null, new RuntimeLogin { Runtime = AgentRuntimeEnum.ClaudeCode, HarborId = "hbr_new", ConfigDirectory = "~/x" }), "a login on another Harbor");
                AssertThrows<RuntimeLoginUnavailableException>(() => RuntimeLoginBinding.Bind(runtime, null, new RuntimeLogin { Runtime = AgentRuntimeEnum.ClaudeCode, ConfigDirectory = "~/x" }), "an Admiral-host login on a Harbor");
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.HarborRuntimeLogins",
                displayName: "Harbor Runtime Logins",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.HarborRuntimeLogins",
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
