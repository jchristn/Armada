namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Runtime login launches (ML-2.1 to ML-2.3, ML-2.14): the per-runtime contract of
    /// <see cref="RuntimeLoginEnvironmentPlanner"/>, exact 1.5.0 behavior for no login and host default logins, inherited
    /// credential stripping, argument conflicts, a missing directory failing the launch, and real launches of every login
    /// runtime against a fake harness that echoes the environment it received. Runs on macOS, Linux and Windows.
    /// </summary>
    public sealed class RuntimeLoginEnvironmentSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("no_login_is_empty_plan", "No login and a host default login produce an empty plan (1.5.0 behavior)", TestTags.Positive, ct =>
            {
                RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                foreach (AgentRuntimeEnum runtime in RuntimeLoginTestKit.LoginRuntimes)
                {
                    AssertTrue(planner.Plan(runtime, null).IsEmpty, runtime + " without a login");
                    RuntimeLogin hostDefault = new RuntimeLogin { Runtime = runtime, Mode = RuntimeLoginModeEnum.HostDefault };
                    RuntimeLoginLaunchPlan plan = planner.Plan(runtime, hostDefault);
                    AssertTrue(plan.IsEmpty, runtime + " host default login");
                    AssertFalse(plan.IsBound, runtime + " host default is not bound");
                    Dictionary<string, string?> environment = new Dictionary<string, string?> { ["ANTHROPIC_API_KEY"] = "host-key" };
                    plan.StripInherited(environment);
                    AssertEqual("host-key", environment["ANTHROPIC_API_KEY"], "a host default launch is never stripped");
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("contract_per_runtime", "Each runtime gets exactly its login variables and arguments", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-contract");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                    foreach (AgentRuntimeEnum runtime in RuntimeLoginTestKit.LoginRuntimes)
                    {
                        RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, runtime, RuntimeLoginModeEnum.ConfigDirectory);
                        RuntimeLoginLaunchPlan plan = planner.Plan(runtime, login);
                        string dir = plan.ConfigDirectory!;
                        AssertTrue(plan.IsBound, runtime + " is bound");
                        Dictionary<string, string> expected = ExpectedVariables(runtime, dir);
                        AssertEqual(expected.Count, plan.EnvironmentOverrides.Count, runtime + " variable count (" + String.Join(", ", plan.EnvironmentOverrides.Keys) + ")");
                        foreach (KeyValuePair<string, string> kvp in expected)
                            AssertEqual(kvp.Value, plan.EnvironmentOverrides[kvp.Key], runtime + " " + kvp.Key);
                        if (runtime == AgentRuntimeEnum.Codex)
                            AssertEqual("-c|cli_auth_credentials_store=\"file\"", String.Join("|", plan.ExtraArguments), "Codex keeps the login in its file store");
                        else if (runtime == AgentRuntimeEnum.OpenCode)
                            AssertEqual("--standalone", String.Join("|", plan.ExtraArguments), "OpenCode runs a private server, never the host's shared service");
                        else
                            AssertEqual(0, plan.ExtraArguments.Count, runtime + " adds no arguments");
                        AssertEqual(0, plan.SensitiveVariables.Count, runtime + " has no secret in subscription mode");
                    }
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("gemini_file_storage_configurable", "GEMINI_FORCE_FILE_STORAGE follows the setting", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-gemini");
                try
                {
                    RuntimeLoginLaunchSettings settings = new RuntimeLoginLaunchSettings { GeminiForceFileStorage = false };
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner(settings);
                    RuntimeLoginLaunchPlan plan = planner.Plan(AgentRuntimeEnum.Gemini, RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.Gemini, RuntimeLoginModeEnum.ConfigDirectory));
                    AssertFalse(plan.EnvironmentOverrides.ContainsKey("GEMINI_FORCE_FILE_STORAGE"), "off when disabled");
                    AssertTrue(plan.RemoveVariables.Contains("GEMINI_FORCE_FILE_STORAGE"), "an inherited value is still stripped");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("gemini_never_uses_shared_keychain", "A Gemini login always removes GEMINI_FORCE_ENCRYPTED_FILE_STORAGE, even when the stripped list is replaced", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-gemini-keychain");
                try
                {
                    RuntimeLoginLaunchSettings settings = new RuntimeLoginLaunchSettings { InheritedCredentialVariables = new List<string> { "ACME_TOKEN" } };
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner(settings);
                    RuntimeLoginLaunchPlan plan = planner.Plan(AgentRuntimeEnum.Gemini, RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.Gemini, RuntimeLoginModeEnum.ConfigDirectory));
                    Dictionary<string, string?> environment = new Dictionary<string, string?> { ["GEMINI_FORCE_ENCRYPTED_FILE_STORAGE"] = "true" };
                    plan.StripInherited(environment);
                    plan.ApplyOverrides(environment);
                    AssertFalse(environment.ContainsKey("GEMINI_FORCE_ENCRYPTED_FILE_STORAGE"), "the shared keychain switch is removed");
                    AssertEqual("true", environment["GEMINI_FORCE_FILE_STORAGE"], "the file store guard is set");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("antigravity_google_account_contract", "An Antigravity Google-account login gets --gemini_dir, the file token store, SSH_CONNECTION and the updater off, and needs the capability check", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-agy");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                    AssertTrue(RuntimeLoginEnvironmentPlanner.SupportsLogins(AgentRuntimeEnum.Antigravity), "Antigravity supports logins");
                    RuntimeLoginLaunchPlan plan = planner.Plan(AgentRuntimeEnum.Antigravity, RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.Antigravity, RuntimeLoginModeEnum.ConfigDirectory));
                    string dir = plan.ConfigDirectory!;
                    AssertTrue(plan.RequiresAccountIsolation, "a Google account needs the capability check");
                    AssertEqual("true", plan.EnvironmentOverrides["AGY_CLI_FORCE_FILE_TOKEN_STORAGE"], "file token store forced (agy 1.5.18)");
                    AssertEqual("true", plan.EnvironmentOverrides["AGY_CLI_DISABLE_AUTO_UPDATE"], "updater off");
                    AssertFalse(String.IsNullOrWhiteSpace(plan.EnvironmentOverrides["SSH_CONNECTION"]), "SSH indicator set (agy 1.5.7)");
                    int at = plan.ExtraArguments.IndexOf("--gemini_dir");
                    AssertTrue(at >= 0 && plan.ExtraArguments[at + 1] == dir, "--gemini_dir names the login directory");
                    AssertTrue(plan.ExtraArguments.Contains("--settings"), "the persisted model provider is overridden");
                    AssertTrue(plan.RemoveVariablePrefixes.Contains("ANTIGRAVITY_"), "profile-moving variables are stripped by prefix");
                    Dictionary<string, string?> environment = new Dictionary<string, string?> { ["ANTIGRAVITY_GEMINI_DIR"] = "/elsewhere", ["AGY_LLM_GATEWAY_URL"] = "http://x", ["PATH"] = "/bin" };
                    plan.StripInherited(environment);
                    AssertFalse(environment.ContainsKey("ANTIGRAVITY_GEMINI_DIR") || environment.ContainsKey("AGY_LLM_GATEWAY_URL"), "inherited agy selectors removed");
                    AssertEqual("/bin", environment["PATH"], "other variables kept");
                    AssertEqual(0, plan.SensitiveVariables.Count, "no secret for a Google account");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("antigravity_api_key_contract", "An Antigravity API-key login sets GEMINI_API_KEY from the key file and selects the gemini provider, with no capability check", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-agy-key");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                    RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.Antigravity, RuntimeLoginModeEnum.ApiKey);
                    File.WriteAllText(planner.ApiKeyFilePath(login.ConfigDirectory!), "agy-test-key-1234");
                    RuntimeLoginLaunchPlan plan = planner.Plan(AgentRuntimeEnum.Antigravity, login);
                    AssertFalse(plan.RequiresAccountIsolation, "an API key needs no account isolation");
                    AssertEqual("agy-test-key-1234", plan.EnvironmentOverrides["GEMINI_API_KEY"]);
                    AssertTrue(plan.SensitiveVariables.Contains("GEMINI_API_KEY"), "the key is marked sensitive");
                    AssertTrue(plan.ExtraArguments.Contains("{\"modelProvider\":\"gemini\"}"), "the gemini provider is selected");
                    AssertFalse(plan.ExtraArguments.Any(a => a.Contains("agy-test-key-1234")), "the key is never an argument");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("antigravity_arguments_checked", "Antigravity flags that move the profile or provider are refused for a login launch; the prompt is free text", TestTags.Negative, ct =>
            {
                RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                planner.ValidateArguments(AgentRuntimeEnum.Antigravity, new[] { "--output-format", "stream-json", "--print", "update the settings" });
                planner.ValidateArguments(AgentRuntimeEnum.Antigravity, new[] { "--print=--settings is a prompt" });
                AssertThrows<RuntimeLoginConflictException>(() => planner.ValidateArguments(AgentRuntimeEnum.Antigravity, new[] { "--gemini_dir=/other" }), "profile override");
                AssertThrows<RuntimeLoginConflictException>(() => planner.ValidateArguments(AgentRuntimeEnum.Antigravity, new[] { "--settings", "{}" }), "settings override");
                return Task.CompletedTask;
            }));

            cases.Add(Case("helper_environment_matches_launch", "Usage helper processes get the same directory variables a launch gets, from the one planner, and the same resolved directory", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-helper");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                    List<AgentRuntimeEnum> runtimes = new List<AgentRuntimeEnum>(RuntimeLoginTestKit.LoginRuntimes) { AgentRuntimeEnum.Antigravity };
                    foreach (AgentRuntimeEnum runtime in runtimes)
                    {
                        RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, runtime, RuntimeLoginModeEnum.ConfigDirectory);
                        RuntimeLoginLaunchPlan plan = planner.Plan(runtime, login);
                        AssertEqual(plan.ConfigDirectory, RuntimeLoginDirectory.Resolve(login.ConfigDirectory, planner.Platform), runtime + " resolves to one string");
                        Dictionary<string, string?> helper = planner.HelperEnvironment(runtime, plan.ConfigDirectory!);
                        foreach (KeyValuePair<string, string> kvp in plan.EnvironmentOverrides)
                            AssertEqual(kvp.Value, helper[kvp.Key], runtime + " helper " + kvp.Key);
                        AssertTrue(helper.ContainsKey("ANTHROPIC_API_KEY") && helper["ANTHROPIC_API_KEY"] == null, runtime + " helper strips inherited keys");
                    }
                    AssertEqual("-c|cli_auth_credentials_store=\"file\"", String.Join("|", planner.HelperArguments(AgentRuntimeEnum.Codex)), "Codex helpers keep the file store");
                    AssertEqual(0, planner.HelperArguments(AgentRuntimeEnum.ClaudeCode).Count, "other helpers add no arguments");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("missing_directory_fails_launch", "A missing login directory fails with RuntimeLoginUnavailable instead of using the default login", TestTags.Negative, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-missing");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                    foreach (AgentRuntimeEnum runtime in RuntimeLoginTestKit.LoginRuntimes)
                    {
                        RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, runtime, RuntimeLoginModeEnum.ConfigDirectory, false);
                        RuntimeLoginUnavailableException? caught = null;
                        try { planner.Plan(runtime, login); }
                        catch (RuntimeLoginUnavailableException ex) { caught = ex; }
                        AssertNotNull(caught, runtime + " refuses a missing directory");
                        AssertEqual(RuntimeFailureKindEnum.RuntimeLoginUnavailable, caught!.FailureKind);
                        AssertEqual(login.Id, caught.LoginId);
                    }

                    RuntimeLogin noDirectory = new RuntimeLogin { Runtime = AgentRuntimeEnum.Codex, Mode = RuntimeLoginModeEnum.ConfigDirectory };
                    AssertThrows<RuntimeLoginUnavailableException>(() => planner.Plan(AgentRuntimeEnum.Codex, noDirectory), "a login without a directory");
                    AssertThrows<RuntimeLoginUnavailableException>(() => planner.Plan(AgentRuntimeEnum.Codex, AgentRuntimeEnum.Codex.ToString(), RuntimeLoginModeEnum.ConfigDirectory, "relative/dir"), "a relative directory");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("mismatched_or_inactive_login_refused", "A login for another runtime, an inactive login, and ApiEndpoint are refused", TestTags.Negative, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-mismatch");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                    RuntimeLogin codex = RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.Codex, RuntimeLoginModeEnum.ConfigDirectory);
                    AssertThrows<RuntimeLoginUnavailableException>(() => planner.Plan(AgentRuntimeEnum.ClaudeCode, codex), "runtime mismatch");
                    codex.Active = false;
                    AssertThrows<RuntimeLoginUnavailableException>(() => planner.Plan(AgentRuntimeEnum.Codex, codex), "inactive");
                    AssertThrows<RuntimeLoginUnavailableException>(() => planner.Plan(AgentRuntimeEnum.ApiEndpoint, "rlg_x", RuntimeLoginModeEnum.ConfigDirectory, root), "ApiEndpoint is not a harness");
                    AssertFalse(RuntimeLoginEnvironmentPlanner.SupportsLogins(AgentRuntimeEnum.ApiEndpoint));
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("strip_list_configurable", "Inherited credential stripping uses the configurable list and removes every listed variable", TestTags.Positive, ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-strip");
                try
                {
                    RuntimeLoginLaunchSettings settings = new RuntimeLoginLaunchSettings();
                    AssertTrue(settings.InheritedCredentialVariables.Contains("ANTHROPIC_API_KEY") && settings.InheritedCredentialVariables.Contains("CODEX_HOME")
                        && settings.InheritedCredentialVariables.Contains("GEMINI_CLI_HOME") && settings.InheritedCredentialVariables.Contains("MUX_CONFIG_DIR"), "defaults cover the verified list");
                    settings.InheritedCredentialVariables = new List<string>(settings.InheritedCredentialVariables) { "ACME_TOKEN", "acme_token", " " };
                    AssertEqual(1, settings.InheritedCredentialVariables.Count(v => String.Equals(v, "ACME_TOKEN", StringComparison.OrdinalIgnoreCase)), "deduplicated");
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner(settings);
                    RuntimeLoginLaunchPlan plan = planner.Plan(AgentRuntimeEnum.ClaudeCode, RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.ConfigDirectory));
                    Dictionary<string, string?> environment = new Dictionary<string, string?>
                    {
                        ["ANTHROPIC_API_KEY"] = "leak", ["OPENAI_API_KEY"] = "leak", ["CLAUDE_CODE_OAUTH_TOKEN"] = "leak",
                        ["ACME_TOKEN"] = "leak", ["PATH"] = "/usr/bin", ["GOOGLE_APPLICATION_CREDENTIALS"] = "leak"
                    };
                    plan.StripInherited(environment);
                    AssertEqual(1, environment.Count, "only PATH survives: " + String.Join(", ", environment.Keys));
                    settings.InheritedCredentialVariables = null!;
                    AssertEqual(RuntimeLoginLaunchSettings.DefaultInheritedCredentialVariables.Count, settings.InheritedCredentialVariables.Count, "null resets to the defaults");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
                return Task.CompletedTask;
            }));

            cases.Add(Case("conflicting_arguments_refused", "Arguments that override the login directory or credential store are refused", TestTags.Negative, ct =>
            {
                RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                AssertThrows<RuntimeLoginConflictException>(() => planner.ValidateArguments(AgentRuntimeEnum.ClaudeCode, new[] { "--print", "--settings", "{}" }), "Claude --settings");
                AssertThrows<RuntimeLoginConflictException>(() => planner.ValidateArguments(AgentRuntimeEnum.ClaudeCode, new[] { "--settings={}" }), "Claude --settings=");
                AssertThrows<RuntimeLoginConflictException>(() => planner.ValidateArguments(AgentRuntimeEnum.Mux, new[] { "--config-dir", "/elsewhere" }), "Mux --config-dir");
                AssertThrows<RuntimeLoginConflictException>(() => planner.ValidateArguments(AgentRuntimeEnum.Codex, new[] { "-c", "cli_auth_credentials_store=\"keyring\"" }), "Codex store override");
                AssertThrows<RuntimeLoginConflictException>(() => planner.ValidateArguments(AgentRuntimeEnum.Codex, new[] { "-c", "forced_login_method=\"api\"" }), "Codex login method override");
                planner.ValidateArguments(AgentRuntimeEnum.ClaudeCode, new[] { "--print", "--setting-sources", "project,local", "--settings-extra" });
                planner.ValidateArguments(AgentRuntimeEnum.Codex, new[] { "exec", "-c", "model=\"gpt\"" });
                planner.ValidateArguments(AgentRuntimeEnum.Gemini, new[] { "--settings", "x" });
                return Task.CompletedTask;
            }));

            cases.Add(Case("bound_mux_with_config_dir_option_refused", "A bound Mux captain whose options name a config directory is refused at launch", TestTags.Negative, async ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-mux-conflict");
                try
                {
                    RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.Mux, RuntimeLoginModeEnum.ConfigDirectory);
                    string record = Path.Combine(root, "record.txt");
                    MuxRuntime runtime = new MuxRuntime(RuntimeLoginTestKit.QuietLogging()) { ExecutablePath = EnvironmentEchoHarness.Write(Path.Combine(root, "bin"), "mux", record) };
                    Captain captain = new Captain("mux-captain") { Runtime = AgentRuntimeEnum.Mux, RuntimeOptionsJson = "{\"schemaVersion\":1,\"configDirectory\":\"/tmp/other-mux\"}" };
                    RuntimeLoginBinding.Bind(runtime, captain, login);
                    string work = Path.Combine(root, "work");
                    Directory.CreateDirectory(work);
                    await AssertThrowsAsync<RuntimeLoginConflictException>(() => runtime.StartAsync(work, "hi", captain: captain, token: ct), "the option would replace the login's directory").ConfigureAwait(false);
                    AssertFalse(File.Exists(record), "nothing was launched");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("bound_mux_with_own_directory_option_launches", "ML-2.6: a Mux captain bound by the upgrade keeps its configDirectory option; when it names the login's own directory the launch runs, with MUX_CONFIG_DIR and no --config-dir", TestTags.Process, async ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-mux-upgraded");
                try
                {
                    RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.Mux, RuntimeLoginModeEnum.ConfigDirectory);
                    string record = Path.Combine(root, "record.txt");
                    MuxRuntime runtime = new MuxRuntime(RuntimeLoginTestKit.QuietLogging()) { ExecutablePath = EnvironmentEchoHarness.Write(Path.Combine(root, "bin"), "mux", record) };
                    runtime.LoginLeases = new RuntimeLoginLeases();
                    string option = login.ConfigDirectory!.Replace("\\", "\\\\");
                    Captain captain = new Captain("mux-upgraded") { Runtime = AgentRuntimeEnum.Mux, LoginId = login.Id, RuntimeOptionsJson = "{\"schemaVersion\":1,\"configDirectory\":\"" + option + "\"}" };
                    RuntimeLoginBinding.Bind(runtime, captain, login);
                    string work = Path.Combine(root, "work");
                    Directory.CreateDirectory(work);
                    TaskCompletionSource<bool> exited = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    runtime.OnProcessExited += (int pid, int? code) => exited.TrySetResult(true);
                    await runtime.StartAsync(work, "hi", captain: captain, token: ct).ConfigureAwait(false);
                    Task finished = await Task.WhenAny(exited.Task, Task.Delay(30000, ct)).ConfigureAwait(false);
                    AssertTrue(finished == exited.Task, "the harness ran");
                    EnvironmentEchoRecord echoed = await EnvironmentEchoHarness.ReadAsync(record, ct).ConfigureAwait(false);
                    AssertEqual(new RuntimeLoginEnvironmentPlanner().Plan(AgentRuntimeEnum.Mux, login).ConfigDirectory, echoed.Get("MUX_CONFIG_DIR"), "the login supplies the directory");
                    AssertFalse(echoed.Arguments.Contains("--config-dir"), "the option is not passed again");
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("launch_env_per_runtime", "A real launch of every login runtime receives the login's variables, wins over caller values, and keeps 1.5.0 behavior without a login", TestTags.Process, async ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-launch");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                    RuntimeLoginLeases leases = new RuntimeLoginLeases();
                    foreach (AgentRuntimeEnum runtime in RuntimeLoginTestKit.LoginRuntimes)
                    {
                        RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, runtime, RuntimeLoginModeEnum.ConfigDirectory);
                        string dir = planner.Plan(runtime, login).ConfigDirectory!;
                        Dictionary<string, string> caller = new Dictionary<string, string> { ["CODEX_HOME"] = "/caller/codex", ["ARMADA_CALLER_VALUE"] = "kept" };
                        EnvironmentEchoRecord bound = await RuntimeLoginTestKit.LaunchAsync(root, runtime, login, planner, leases, caller, false, null, ct).ConfigureAwait(false);
                        foreach (KeyValuePair<string, string> kvp in ExpectedVariables(runtime, dir))
                            AssertEqual(kvp.Value, bound.Get(kvp.Key), runtime + " child received " + kvp.Key);
                        if (runtime == AgentRuntimeEnum.Codex) AssertEqual(dir, bound.Get("CODEX_HOME"), "the login wins over the caller's CODEX_HOME");
                        AssertEqual("kept", bound.Get("ARMADA_CALLER_VALUE"), runtime + " keeps other caller variables");
                        if (runtime == AgentRuntimeEnum.Codex && !OperatingSystem.IsWindows())
                        {
                            int index = bound.Arguments.IndexOf("cli_auth_credentials_store=\"file\"");
                            AssertTrue(index > 0 && bound.Arguments[index - 1] == "-c", "Codex received the file store override");
                        }
                        AssertEqual(0, leases.SharedCount(login.Id), runtime + " released its lease after exit");

                        EnvironmentEchoRecord unbound = await RuntimeLoginTestKit.LaunchAsync(root, runtime, null, planner, leases, null, false, null, ct).ConfigureAwait(false);
                        foreach (string key in ExpectedVariables(runtime, dir).Keys)
                        {
                            if (key == "HOME" || key == "USERPROFILE") AssertNotEqual(dir, unbound.Get(key) ?? String.Empty, runtime + " " + key + " without a login");
                            else AssertEqual(Environment.GetEnvironmentVariable(key), unbound.Get(key), runtime + " " + key + " is inherited unchanged without a login");
                        }
                    }
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("launch_strips_inherited_credentials", "A bound launch never inherits a host credential variable; an unbound launch still does", TestTags.Process, async ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-inherit");
                string variable = "ARMADA_TEST_INHERITED_SECRET_" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
                try
                {
                    Environment.SetEnvironmentVariable(variable, "host-secret");
                    RuntimeLoginLaunchSettings settings = new RuntimeLoginLaunchSettings();
                    settings.InheritedCredentialVariables = new List<string>(settings.InheritedCredentialVariables) { variable };
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner(settings);
                    RuntimeLoginLeases leases = new RuntimeLoginLeases();
                    RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, AgentRuntimeEnum.ClaudeCode, RuntimeLoginModeEnum.ConfigDirectory);

                    EnvironmentEchoRecord bound = await RuntimeLoginTestKit.LaunchAsync(root, AgentRuntimeEnum.ClaudeCode, login, planner, leases, null, false, null, ct).ConfigureAwait(false);
                    AssertNull(bound.Get(variable), "stripped from a bound launch");
                    EnvironmentEchoRecord unbound = await RuntimeLoginTestKit.LaunchAsync(root, AgentRuntimeEnum.ClaudeCode, null, planner, leases, null, false, null, ct).ConfigureAwait(false);
                    AssertEqual("host-secret", unbound.Get(variable), "an unbound launch is unchanged from 1.5.0");
                }
                finally
                {
                    Environment.SetEnvironmentVariable(variable, null);
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("isolated_launch_keeps_login", "An isolated launch of a bound captain still sees the login's directory (Codex, Gemini, Mux)", TestTags.Process, async ct =>
            {
                string root = RuntimeLoginTestKit.NewRoot("armada-login-isolated");
                try
                {
                    RuntimeLoginEnvironmentPlanner planner = new RuntimeLoginEnvironmentPlanner();
                    RuntimeLoginLeases leases = new RuntimeLoginLeases();
                    foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Mux })
                    {
                        RuntimeLogin login = RuntimeLoginTestKit.NewLogin(root, runtime, RuntimeLoginModeEnum.ConfigDirectory);
                        string dir = planner.Plan(runtime, login).ConfigDirectory!;
                        EnvironmentEchoRecord record = await RuntimeLoginTestKit.LaunchAsync(root, runtime, login, planner, leases, null, true, null, ct).ConfigureAwait(false);
                        foreach (KeyValuePair<string, string> kvp in ExpectedVariables(runtime, dir))
                            AssertEqual(kvp.Value, record.Get(kvp.Key), runtime + " isolated launch keeps " + kvp.Key);
                    }
                }
                finally
                {
                    RuntimeLoginTestKit.DeleteRoot(root);
                }
            }));

            cases.Add(Case("binding_checks_runtime_and_host", "Binding refuses a login for another runtime or another host, and clears a previous login", TestTags.Negative, ct =>
            {
                ClaudeCodeRuntime runtime = new ClaudeCodeRuntime(RuntimeLoginTestKit.QuietLogging());
                Captain claude = new Captain("claude-captain") { Runtime = AgentRuntimeEnum.ClaudeCode };
                RuntimeLogin codexLogin = new RuntimeLogin { Runtime = AgentRuntimeEnum.Codex, ConfigDirectory = "/x" };
                AssertThrows<RuntimeLoginUnavailableException>(() => RuntimeLoginBinding.Bind(runtime, claude, codexLogin), "runtime mismatch");
                RuntimeLogin harborLogin = new RuntimeLogin { Runtime = AgentRuntimeEnum.ClaudeCode, ConfigDirectory = "/x", HarborId = "hbr_other" };
                AssertThrows<RuntimeLoginUnavailableException>(() => RuntimeLoginBinding.Bind(runtime, claude, harborLogin), "a Harbor login cannot launch on the Admiral host");
                RuntimeLogin local = new RuntimeLogin { Runtime = AgentRuntimeEnum.ClaudeCode, ConfigDirectory = "/x" };
                RuntimeLoginBinding.Bind(runtime, claude, local);
                AssertEqual(local.Id, runtime.Login?.Id, "bound");
                RuntimeLoginBinding.Bind(runtime, claude, null);
                AssertNull(runtime.Login, "cleared for the next launch");
                return Task.CompletedTask;
            }));

            cases.Add(Case("null_resolver_resolves_nothing", "The default resolver leaves every captain on its host default login", TestTags.Positive, async ct =>
            {
                ClaudeCodeRuntime runtime = new ClaudeCodeRuntime(RuntimeLoginTestKit.QuietLogging());
                Captain captain = new Captain("c") { Runtime = AgentRuntimeEnum.ClaudeCode, LoginId = "rlg_whatever" };
                AgentRuntimeFactory factory = new AgentRuntimeFactory(RuntimeLoginTestKit.QuietLogging());
                AssertTrue(factory.LoginResolver is NullRuntimeLoginResolver, "the factory default");
                RuntimeLogin? login = await RuntimeLoginBinding.BindAsync(runtime, captain, factory.LoginResolver, ct).ConfigureAwait(false);
                AssertNull(login);
                AssertNull(runtime.Login);
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.RuntimeLoginEnvironment",
                displayName: "Runtime Login Environment",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static Dictionary<string, string> ExpectedVariables(AgentRuntimeEnum runtime, string dir)
        {
            Dictionary<string, string> expected = new Dictionary<string, string>(StringComparer.Ordinal);
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    expected["CLAUDE_CONFIG_DIR"] = dir;
                    expected["CLAUDE_SECURESTORAGE_CONFIG_DIR"] = dir;
                    expected["ANTHROPIC_CONFIG_DIR"] = Path.Combine(dir, "anthropic");
                    break;
                case AgentRuntimeEnum.Codex:
                    expected["CODEX_HOME"] = dir;
                    break;
                case AgentRuntimeEnum.Gemini:
                    expected["GEMINI_CLI_HOME"] = dir;
                    expected["GEMINI_FORCE_FILE_STORAGE"] = "true";
                    break;
                case AgentRuntimeEnum.Cursor:
                    expected["HOME"] = dir;
                    if (OperatingSystem.IsWindows()) expected["USERPROFILE"] = dir;
                    break;
                case AgentRuntimeEnum.OpenCode:
                    expected["XDG_DATA_HOME"] = Path.Combine(dir, "data");
                    expected["XDG_CONFIG_HOME"] = Path.Combine(dir, "config");
                    expected["XDG_STATE_HOME"] = Path.Combine(dir, "state");
                    expected["XDG_CACHE_HOME"] = Path.Combine(dir, "cache");
                    break;
                case AgentRuntimeEnum.Pi:
                    expected["PI_CODING_AGENT_DIR"] = dir;
                    break;
                case AgentRuntimeEnum.Mux:
                    expected["MUX_CONFIG_DIR"] = dir;
                    break;
            }
            return expected;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.RuntimeLoginEnvironment",
                caseId: caseId,
                displayName: displayName,
                executeAsync: body,
                tags: new List<string> { tag });
        }

        #endregion
    }
}
