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
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Runtime login probes (ML-3.1, ML-3.2, ML-3.10) against fake harness executables that replay recorded CLI output:
    /// signed in, signed out, expired, CLI missing, timeout and garbage output for each harness with a status command, the
    /// file checks of Gemini and Mux, API-key logins, the no-keyring rule, the login environment reaching the CLI, and the
    /// Harbor probe message pair. Nothing touches a real login.
    /// </summary>
    public sealed class RuntimeLoginProbeSuite : IArmadaTestSuite
    {
        #region Private-Members

        private static readonly string _ClaudeSignedIn = "{\"loggedIn\": true, \"authMethod\": \"claude.ai\", \"apiProvider\": \"firstParty\", \"email\": \"personal@example.com\", \"orgName\": \"Example Org\", \"subscriptionType\": \"max\", \"loginExpiresAt\": \"2030-01-01T00:00:00Z\"}";
        private static readonly string _ClaudeSignedOut = "{\"loggedIn\": false, \"authMethod\": \"none\", \"apiProvider\": \"firstParty\", \"projectsDirectory\": \"/x/projects\", \"configDirectory\": \"/x\", \"loginExpiresAt\": null}";
        private static readonly string _ClaudeExpired = "{\"loggedIn\": false, \"authMethod\": \"claude.ai\", \"loginExpiresAt\": 1577836800000}";
        private static readonly string _Garbage = "Segmentation fault while reading secret-token-abc123\n";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("claude_signed_in", "Claude auth status JSON signed in yields the account email, organization, plan and expiry, with the login's variables set", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-probe-claude");
                FakeLoginCli fake = kit.Install(AgentRuntimeEnum.ClaudeCode, _ClaudeSignedIn, "", 0);
                string directory = kit.LoginDirectory("claude one");
                RuntimeLoginProbeResult result = await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_p1", RuntimeLoginModeEnum.ConfigDirectory, directory, false, 0, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, result.Status, result.StatusDetail);
                AssertEqual("personal@example.com", result.AccountEmail);
                AssertEqual("Example Org", result.AccountOrganization);
                AssertEqual("max", result.AccountPlan);
                AssertEqual(new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc), result.LoginExpiresUtc);
                AssertEqual(directory, fake.LastEnvironment("CLAUDE_CONFIG_DIR"), "login directory reaches the CLI");
                AssertEqual(directory, fake.LastEnvironment("CLAUDE_SECURESTORAGE_CONFIG_DIR"));
                AssertContains("auth", fake.LastArguments());
                AssertContains("status", fake.LastArguments());
            }));

            cases.Add(Case("claude_signed_out_and_expired", "Claude auth status loggedIn false is SignedOut, and with a past expiry Expired", TestTags.Negative, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-probe-claude-out");
                kit.Install(AgentRuntimeEnum.ClaudeCode, _ClaudeSignedOut, "", 1);
                string directory = kit.LoginDirectory("claude-out");
                RuntimeLoginProbeResult outResult = await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_p2", RuntimeLoginModeEnum.ConfigDirectory, directory, false, 0, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, outResult.Status);
                AssertNull(outResult.AccountEmail);

                RuntimeLoginProbeContext context = new RuntimeLoginProbeContext { Runtime = AgentRuntimeEnum.ClaudeCode, Executable = "claude" };
                RuntimeLoginProbeResult expired = ClaudeLoginProbe.Parse(new RuntimeLoginCommandOutcome { ExitCode = 1, Stdout = _ClaudeExpired }, context, DateTime.UtcNow);
                AssertEqual(RuntimeLoginStatusEnum.Expired, expired.Status);
                AssertEqual(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc), expired.LoginExpiresUtc);
            }));

            cases.Add(Case("codex_states", "Codex login status: Logged in is SignedIn, Not logged in is SignedOut, expired is Expired, and the credential store override is passed", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-probe-codex");
                FakeLoginCli fake = kit.Install(AgentRuntimeEnum.Codex, "", "Logged in using ChatGPT\n", 0);
                string directory = kit.LoginDirectory("codex-a");
                RuntimeLoginProbeResult signedIn = await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.Codex, "rlg_c1", RuntimeLoginModeEnum.ConfigDirectory, directory, false, 0, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, signedIn.Status, signedIn.StatusDetail);
                AssertEqual(directory, fake.LastEnvironment("CODEX_HOME"));
                AssertContains("cli_auth_credentials_store", fake.LastArguments());
                AssertContains("login", fake.LastArguments());

                RuntimeLoginProbeContext context = new RuntimeLoginProbeContext { Runtime = AgentRuntimeEnum.Codex, Executable = "codex" };
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, CodexLoginProbe.Parse(new RuntimeLoginCommandOutcome { ExitCode = 1, Stderr = "Not logged in\n" }, context).Status);
                AssertEqual(RuntimeLoginStatusEnum.Expired, CodexLoginProbe.Parse(new RuntimeLoginCommandOutcome { ExitCode = 1, Stderr = "Your access token has expired; run codex login\n" }, context).Status);
                RuntimeLoginProbeResult key = CodexLoginProbe.Parse(new RuntimeLoginCommandOutcome { ExitCode = 0, Stderr = "Logged in using an API key - sk-proj-***abcd\n" }, context);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, key.Status);
                AssertFalse((key.StatusDetail ?? "").Contains("sk-", StringComparison.Ordinal), "the key preview is never copied");
            }));

            cases.Add(Case("antigravity_states", "Antigravity: no token file is SignedOut without running agy; a listed model is SignedIn; the sign-in message is SignedOut", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-probe-agy");
                FakeLoginCli fake = kit.Install(AgentRuntimeEnum.Antigravity, "gemini-4-neon-high\n", "", 0);
                string directory = kit.LoginDirectory("agy-a");
                RuntimeLoginProbeResult empty = await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.Antigravity, "rlg_a1", RuntimeLoginModeEnum.ConfigDirectory, directory, false, 0, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, empty.Status);
                AssertEqual(0, fake.Runs, "agy is not run for an empty profile");

                RuntimeLoginHostTestKit.WriteFile(Path.Combine(directory, AntigravityLoginEnvironment.TokenFileRelativePath), "{}");
                RuntimeLoginProbeResult signedIn = await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.Antigravity, "rlg_a1", RuntimeLoginModeEnum.ConfigDirectory, directory, false, 0, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, signedIn.Status, signedIn.StatusDetail);
                AssertEqual("true", fake.LastEnvironment(AntigravityLoginEnvironment.ForceFileTokenStorageVariable));
                AssertEqual("true", fake.LastEnvironment(AntigravityLoginEnvironment.DisableAutoUpdateVariable));
                AssertContains("--gemini_dir", fake.LastArguments());
                AssertContains("models", fake.LastArguments());

                RuntimeLoginProbeContext context = new RuntimeLoginProbeContext { Runtime = AgentRuntimeEnum.Antigravity, Executable = "agy" };
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, AntigravityLoginProbe.Parse(new RuntimeLoginCommandOutcome { ExitCode = 1, Stderr = "Error: Please sign in to view available models. Launch the CLI without arguments to sign in." }, context).Status);
            }));

            cases.Add(Case("cursor_unverified", "Cursor status: Logged in as reads the email and the detail says the contract is unverified", TestTags.Positive, ct =>
            {
                RuntimeLoginProbeContext context = new RuntimeLoginProbeContext { Runtime = AgentRuntimeEnum.Cursor, Executable = "cursor-agent" };
                RuntimeLoginProbeResult signedIn = CursorLoginProbe.Parse(new RuntimeLoginCommandOutcome { ExitCode = 0, Stdout = "✓ Logged in as work@example.net\n" }, context);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, signedIn.Status);
                AssertEqual("work@example.net", signedIn.AccountEmail);
                AssertContains("not been verified", signedIn.StatusDetail ?? "");
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, CursorLoginProbe.Parse(new RuntimeLoginCommandOutcome { ExitCode = 1, Stdout = "Not logged in" }, context).Status);
                AssertFalse(new CursorLoginProbe().Verified, "Cursor is marked unverified");
                return Task.CompletedTask;
            }));

            cases.Add(Case("gemini_and_mux_files", "Gemini reads only file presence and the active email; Mux checks endpoints.json; OpenCode and Pi stay Unverified", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-probe-gemini");
                string gemini = kit.LoginDirectory("gemini-a");
                RuntimeLoginProbeResult none = await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.Gemini, "rlg_g1", RuntimeLoginModeEnum.ConfigDirectory, gemini, false, 0, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, none.Status);
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(gemini, ".gemini", "oauth_creds.json"), "{\"refresh_token\":\"synthetic-refresh\"}");
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(gemini, ".gemini", "google_accounts.json"), "{\"active\":\"foundation@example.org\",\"old\":[]}");
                RuntimeLoginProbeResult signedIn = await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.Gemini, "rlg_g1", RuntimeLoginModeEnum.ConfigDirectory, gemini, false, 0, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, signedIn.Status);
                AssertEqual("foundation@example.org", signedIn.AccountEmail);
                AssertFalse((signedIn.StatusDetail ?? "").Contains("synthetic", StringComparison.Ordinal), "no token in the result");

                string mux = kit.LoginDirectory("mux-a");
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, (await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.Mux, "rlg_m1", RuntimeLoginModeEnum.ConfigDirectory, mux, false, 0, ct).ConfigureAwait(false)).Status);
                RuntimeLoginHostTestKit.WriteFile(Path.Combine(mux, "endpoints.json"), "{\"endpoints\":[]}");
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, (await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.Mux, "rlg_m1", RuntimeLoginModeEnum.ConfigDirectory, mux, false, 0, ct).ConfigureAwait(false)).Status);

                string pi = kit.LoginDirectory("pi-a");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, (await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.Pi, "rlg_pi", RuntimeLoginModeEnum.ConfigDirectory, pi, false, 0, ct).ConfigureAwait(false)).Status);
                string open = kit.LoginDirectory("opencode-a");
                AssertEqual(RuntimeLoginStatusEnum.Unverified, (await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.OpenCode, "rlg_oc", RuntimeLoginModeEnum.ConfigDirectory, open, false, 0, ct).ConfigureAwait(false)).Status);
            }));

            cases.Add(Case("cli_missing_timeout_garbage", "A missing CLI and a timeout are Error with a reason; garbage output is Error without echoing the output", TestTags.Negative, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-probe-errors");
                string directory = kit.LoginDirectory("claude-x");
                RuntimeLoginProbeResult missing = await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_e1", RuntimeLoginModeEnum.ConfigDirectory, directory, false, 0, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.Error, missing.Status);
                AssertContains("not found", missing.StatusDetail ?? "");

                FakeLoginCli slow = FakeLoginCli.Create("claude", _ClaudeSignedIn, "", 0, 10);
                try
                {
                    RuntimeLoginProbeContext context = new RuntimeLoginProbeContext
                    {
                        Runtime = AgentRuntimeEnum.ClaudeCode,
                        Executable = slow.Path,
                        Timeout = TimeSpan.FromSeconds(1)
                    };
                    DateTime started = DateTime.UtcNow;
                    RuntimeLoginProbeResult timedOut = await new ClaudeLoginProbe().ProbeAsync(context, new RuntimeLoginCommandRunner(), ct).ConfigureAwait(false);
                    AssertEqual(RuntimeLoginStatusEnum.Error, timedOut.Status);
                    AssertContains("did not finish", timedOut.StatusDetail ?? "");
                    AssertTrue(DateTime.UtcNow - started < TimeSpan.FromSeconds(8), "the deadline stops the CLI");
                }
                finally
                {
                    slow.Dispose();
                }

                kit.Install(AgentRuntimeEnum.ClaudeCode, _Garbage, "", 2);
                RuntimeLoginProbeResult garbage = await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_e1", RuntimeLoginModeEnum.ConfigDirectory, directory, false, 0, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.Error, garbage.Status);
                AssertContains("does not recognize", garbage.StatusDetail ?? "");
                AssertFalse((garbage.StatusDetail ?? "").Contains("secret-token", StringComparison.Ordinal), "output is never echoed");

                RuntimeLoginProbeContext codex = new RuntimeLoginProbeContext { Runtime = AgentRuntimeEnum.Codex, Executable = "codex" };
                AssertEqual(RuntimeLoginStatusEnum.Error, CodexLoginProbe.Parse(new RuntimeLoginCommandOutcome { ExitCode = 3, Stdout = _Garbage }, codex).Status);
                RuntimeLoginProbeContext agy = new RuntimeLoginProbeContext { Runtime = AgentRuntimeEnum.Antigravity, Executable = "agy" };
                AssertEqual(RuntimeLoginStatusEnum.Error, AntigravityLoginProbe.Parse(new RuntimeLoginCommandOutcome { ExitCode = 3, Stderr = _Garbage }, agy).Status);
            }));

            cases.Add(Case("missing_directory_and_links", "A login whose directory is missing is SignedOut; one that passes through a link is Error", TestTags.Negative, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-probe-dir");
                kit.Install(AgentRuntimeEnum.ClaudeCode, _ClaudeSignedIn, "", 0);
                string gone = kit.LoginDirectory("gone", false);
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, (await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_d1", RuntimeLoginModeEnum.ConfigDirectory, gone, false, 0, ct).ConfigureAwait(false)).Status);

                string real = kit.LoginDirectory("real");
                string link = Path.Combine(kit.Platform.ManagedRoot, "link");
                if (!TryCreateDirectoryLink(link, real)) return;
                AssertEqual(RuntimeLoginStatusEnum.Error, (await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_d1", RuntimeLoginModeEnum.ConfigDirectory, link, false, 0, ct).ConfigureAwait(false)).Status);
            }));

            cases.Add(Case("api_key_logins", "An API-key login is SignedIn when its key file exists, SignedOut without it or after an auth failure, and never runs the CLI", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-probe-key");
                FakeLoginCli fake = kit.Install(AgentRuntimeEnum.ClaudeCode, _ClaudeSignedOut, "", 1);
                string directory = kit.LoginDirectory("claude-key");
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, (await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_k1", RuntimeLoginModeEnum.ApiKey, directory, false, 0, ct).ConfigureAwait(false)).Status);
                kit.Platform.WritePrivateFile(kit.Planner.ApiKeyFilePath(directory), "sk-test-0001");
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, (await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_k1", RuntimeLoginModeEnum.ApiKey, directory, false, 0, ct).ConfigureAwait(false)).Status);
                RuntimeLoginProbeResult failed = await kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_k1", RuntimeLoginModeEnum.ApiKey, directory, true, 0, ct).ConfigureAwait(false);
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, failed.Status);
                AssertContains("failed to authenticate", failed.StatusDetail ?? "");
                AssertEqual(0, fake.Runs, "no request is spent on an API key");
            }));

            cases.Add(Case("no_keyring_on_headless_linux", "A host default Codex or Antigravity login on Linux without a session bus is SignedOut 'no keyring available'; other hosts and logins are unchanged", TestTags.Negative, ct =>
            {
                RuntimeLoginKeyring keyring = new RuntimeLoginKeyring();
                RuntimeLoginProbeResult error = RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Error, "boom");
                RuntimeLoginProbeContext headless = new RuntimeLoginProbeContext { Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.HostDefault, Platform = HostPlatformEnum.Linux, EnvironmentLookup = name => null };
                RuntimeLoginProbeResult applied = keyring.Apply(error, headless);
                AssertEqual(RuntimeLoginStatusEnum.SignedOut, applied.Status);
                AssertContains("no keyring available", applied.StatusDetail ?? "");

                RuntimeLoginProbeContext desktop = new RuntimeLoginProbeContext { Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.HostDefault, Platform = HostPlatformEnum.Linux, EnvironmentLookup = name => name == "DBUS_SESSION_BUS_ADDRESS" ? "unix:path=/run/user/1/bus" : null };
                AssertEqual(RuntimeLoginStatusEnum.Error, keyring.Apply(error, desktop).Status, "a desktop session has a keyring");
                RuntimeLoginProbeContext mac = new RuntimeLoginProbeContext { Runtime = AgentRuntimeEnum.Antigravity, Mode = RuntimeLoginModeEnum.HostDefault, Platform = HostPlatformEnum.MacOs, EnvironmentLookup = name => null };
                AssertEqual(RuntimeLoginStatusEnum.Error, keyring.Apply(error, mac).Status, "macOS always has one");
                RuntimeLoginProbeContext owned = new RuntimeLoginProbeContext { Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ConfigDirectory, Platform = HostPlatformEnum.Linux, EnvironmentLookup = name => null };
                AssertEqual(RuntimeLoginStatusEnum.Error, keyring.Apply(error, owned).Status, "a login with its own directory never needs a keyring");
                return Task.CompletedTask;
            }));

            cases.Add(Case("harbor_probe_message", "The probe request and result travel as runtimeLoginProbe and runtimeLoginProbeResult, and the host handler answers with the observation", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-probe-harbor");
                kit.Install(AgentRuntimeEnum.ClaudeCode, _ClaudeSignedIn, "", 0);
                string directory = kit.LoginDirectory("claude-harbor");
                HarborRuntimeLoginProbeRequest request = new HarborRuntimeLoginProbeRequest { RequestId = "req1", LoginId = "rlg_h1", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = directory };
                string json = JsonSerializer.Serialize<HarborMessage>(request);
                AssertContains("\"type\":\"runtimeLoginProbe\"", json);
                HarborRuntimeLoginProbeRequest? parsed = JsonSerializer.Deserialize<HarborMessage>(json) as HarborRuntimeLoginProbeRequest;
                AssertNotNull(parsed);

                HarborRuntimeLoginReply reply = await kit.Operations.HandleAsync(parsed!, ct).ConfigureAwait(false);
                string replyJson = JsonSerializer.Serialize<HarborMessage>(reply);
                AssertContains("\"type\":\"runtimeLoginProbeResult\"", replyJson);
                HarborRuntimeLoginProbeResult? result = JsonSerializer.Deserialize<HarborMessage>(replyJson) as HarborRuntimeLoginProbeResult;
                AssertNotNull(result);
                AssertTrue(result!.Success);
                AssertEqual("req1", result.RequestId);
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, result.Status);
                AssertEqual("personal@example.com", result.AccountEmail);
                AssertEqual(RuntimeLoginPlatforms.CurrentPlatform(), result.HostPlatform);
            }));

            cases.Add(Case("probe_waits_for_exclusive_lease", "A probe takes the login's shared lease, so it waits while an import holds the exclusive one", TestTags.Positive, async ct =>
            {
                using RuntimeLoginHostTestKit kit = new RuntimeLoginHostTestKit("armada-probe-lease");
                kit.Install(AgentRuntimeEnum.ClaudeCode, _ClaudeSignedIn, "", 0);
                string directory = kit.LoginDirectory("claude-lease");
                AssertTrue(kit.Leases.TryAcquireExclusive("rlg_l1", out IDisposable? exclusive));
                Task<RuntimeLoginProbeResult> probe = kit.Operations.Prober.ProbeAsync(AgentRuntimeEnum.ClaudeCode, "rlg_l1", RuntimeLoginModeEnum.ConfigDirectory, directory, false, 0, ct);
                await Task.Delay(200, ct).ConfigureAwait(false);
                AssertFalse(probe.IsCompleted, "waits for the exclusive lease");
                exclusive!.Dispose();
                AssertEqual(RuntimeLoginStatusEnum.SignedIn, (await probe.ConfigureAwait(false)).Status);
                AssertEqual(0, kit.Leases.SharedCount("rlg_l1"), "released");
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.RuntimeLoginProbe",
                displayName: "Runtime Login Probes",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Create a directory symbolic link, or return false where the host does not allow it (Windows without the privilege).
        /// </summary>
        /// <param name="link">Link path.</param>
        /// <param name="target">Target directory.</param>
        /// <returns>True when created.</returns>
        internal static bool TryCreateDirectoryLink(string link, string target)
        {
            try
            {
                Directory.CreateSymbolicLink(link, target);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is PlatformNotSupportedException)
            {
                return false;
            }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.RuntimeLoginProbe",
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
