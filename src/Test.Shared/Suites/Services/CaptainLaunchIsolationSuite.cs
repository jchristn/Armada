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
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for <see cref="ArmadaMcpConfigBuilder"/> and <see cref="CaptainLaunchIsolationPlanner"/>.
    /// Positive cases confirm each runtime yields the right scoped-config files, arguments, and environment
    /// overrides; negative cases confirm an invalid port or missing scoped directory produces an empty plan
    /// (so isolation never half-applies and disabled launches stay unchanged).
    /// </summary>
    public sealed class CaptainLaunchIsolationSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the launch-isolation suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            string scoped = Path.Combine(Path.GetTempPath(), "armada-isolation-test");

            // ---- MCP config builder ----
            cases.Add(Case("mcp_url_matches_installer", "MCP URL matches the installer endpoint", TestTags.Positive, () =>
            {
                AssertEqual("http://localhost:7891/mcp", ArmadaMcpConfigBuilder.GetMcpUrl(7891));
            }));

            cases.Add(Case("keyed_config_registers_armada_http", "Keyed config registers the armada HTTP server", TestTags.Positive, () =>
            {
                string json = ArmadaMcpConfigBuilder.BuildKeyedMcpServersJson(7891);
                McpKeyedConfigFile config = JsonSerializer.Deserialize<McpKeyedConfigFile>(json)!;
                AssertNotNull(config.McpServers, "expected mcpServers key");
                AssertTrue(config.McpServers!.ContainsKey("armada"), "expected armada server key");
                McpKeyedServerEntry armada = config.McpServers["armada"];
                AssertEqual("http://localhost:7891/mcp", armada.Url, "expected mcp url");
                AssertEqual("http", armada.Type, "expected http transport");
                AssertNull(armada.Headers, "no headers without a session token");
            }));

            cases.Add(Case("mux_config_uses_servers_array", "Mux config uses a named servers array with mcpPath", TestTags.Positive, () =>
            {
                string json = ArmadaMcpConfigBuilder.BuildMuxServersJson(7891);
                MuxServersFile config = JsonSerializer.Deserialize<MuxServersFile>(json)!;
                AssertNotNull(config.Servers, "expected servers array");
                AssertEqual(1, config.Servers!.Count, "one server");
                MuxServerEntry server = config.Servers[0];
                AssertEqual("armada", server.Name, "expected armada name");
                AssertEqual("/mcp", server.McpPath, "expected mcpPath");
                AssertEqual("http://localhost:7891", server.Url, "expected base url");
                AssertEqual("http", server.Transport, "expected http transport");
            }));

            // ---- Planner: Claude Code ----
            cases.Add(Case("plan_claude_injects_strict_mcp", "Claude plan injects strict MCP config + scoped file", TestTags.Positive, () =>
            {
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(AgentRuntimeEnum.ClaudeCode, 7891, scoped);
                AssertFalse(plan.IsEmpty, "expected a non-empty plan");
                AssertTrue(plan.ExtraArguments.Contains("--strict-mcp-config"), "expected --strict-mcp-config");
                AssertTrue(plan.ExtraArguments.Contains("--mcp-config"), "expected --mcp-config");
                AssertTrue(plan.ExtraArguments.Contains("--setting-sources"), "expected --setting-sources");
                AssertTrue(plan.ExtraArguments.Contains("project,local"), "expected project,local source list");
                AssertEqual(1, plan.FilesToWrite.Count);
                AssertEqual("armada-mcp.json", plan.FilesToWrite[0].RelativePath);
                // The --mcp-config value must be the absolute path to the scoped file.
                int idx = plan.ExtraArguments.IndexOf("--mcp-config");
                AssertEqual(Path.Combine(scoped, "armada-mcp.json"), plan.ExtraArguments[idx + 1]);
            }));

            // ---- Planner: Codex ----
            cases.Add(Case("plan_codex_disables_host_servers_by_override", "Codex plan disables every host server and adds Armada through -c overrides, without moving CODEX_HOME", TestTags.Positive, () =>
            {
                CaptainThreadMcpPlanRequest request = IsolationRequest(AgentRuntimeEnum.Codex, scoped, null);
                request.HostCodexConfigToml = "[mcp_servers.armada]\nurl = \"http://localhost:7891/mcp\"\n\n[mcp_servers.docs]\ncommand = \"docs-mcp\"\n";
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(request);
                AssertFalse(plan.IsEmpty, "expected a non-empty plan");
                AssertFalse(plan.EnvironmentOverrides.ContainsKey("CODEX_HOME"), "CODEX_HOME holds the login and must not move");
                AssertEqual(0, plan.FilesToWrite.Count, "no scoped config.toml");
                AssertTrue(plan.ExtraArguments.Contains("mcp_servers.armada.enabled=false"), "the host armada entry is disabled");
                AssertTrue(plan.ExtraArguments.Contains("mcp_servers.docs.enabled=false"), "every other host server is disabled");
                AssertTrue(plan.ExtraArguments.Any(a => a.StartsWith("mcp_servers." + CaptainThreadMcpPlanner.AlternateServerName + "={ url = \"http://localhost:7891/mcp\"", StringComparison.Ordinal)), "a fresh Armada entry is added");
            }));

            cases.Add(Case("plan_codex_token_travels_in_environment", "Codex isolation sends the session token from the environment, never on the command line", TestTags.Positive, () =>
            {
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(IsolationRequest(AgentRuntimeEnum.Codex, scoped, "tok_secret_value"));
                AssertFalse(plan.ExtraArguments.Any(a => a.Contains("tok_secret_value")), "token not in argv");
                AssertEqual("tok_secret_value", plan.EnvironmentOverrides[CaptainThreadMcpPlanner.TokenEnvironmentVariable]);
                AssertTrue(plan.ExtraArguments.Any(a => a.Contains("env_http_headers") && a.Contains(CaptainThreadMcpPlanner.TokenEnvironmentVariable)), "header reads the token variable");
            }));

            // ---- Planner: Gemini / Cursor (credential location kept) ----
            cases.Add(Case("plan_gemini_uses_system_settings", "Gemini plan adds Armada through a scoped system settings file and keeps HOME", TestTags.Positive, () =>
            {
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(IsolationRequest(AgentRuntimeEnum.Gemini, scoped, null));
                AssertFalse(plan.EnvironmentOverrides.ContainsKey("HOME"), "HOME holds the login and must not move");
                AssertFalse(plan.EnvironmentOverrides.ContainsKey("GEMINI_CLI_HOME"), "GEMINI_CLI_HOME holds the login and must not move");
                AssertEqual(Path.Combine(scoped, CaptainLaunchIsolationPlanner.GeminiSystemSettingsFileName), plan.EnvironmentOverrides[CaptainLaunchIsolationPlanner.GeminiSystemSettingsVariable]);
                AssertEqual(CaptainLaunchIsolationPlanner.GeminiSystemSettingsFileName, plan.FilesToWrite[0].RelativePath);
                AssertFalse(plan.FilesToWrite[0].RelativeToWorkingDirectory, "nothing in the worktree");
                int idx = plan.ExtraArguments.IndexOf("--allowed-mcp-server-names");
                AssertTrue(idx >= 0 && plan.ExtraArguments[idx + 1] == CaptainThreadMcpPlanner.ServerName, "only the Armada server is allowed");
            }));

            cases.Add(Case("plan_cursor_uses_project_file", "Cursor plan writes a git-excluded project mcp.json that is removed after exit and keeps HOME", TestTags.Positive, () =>
            {
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(IsolationRequest(AgentRuntimeEnum.Cursor, scoped, null));
                AssertFalse(plan.EnvironmentOverrides.ContainsKey("HOME"), "HOME holds the login and must not move");
                AssertEqual(Path.Combine(".cursor", "mcp.json"), plan.FilesToWrite[0].RelativePath);
                AssertTrue(plan.FilesToWrite[0].RelativeToWorkingDirectory && plan.FilesToWrite[0].ExcludeFromGit && plan.FilesToWrite[0].RemoveAfterExit, "project file, excluded and removed");
            }));

            // ---- Planner: Mux ----
            cases.Add(Case("plan_mux_uses_strict_mcp_config", "Mux plan passes a strict scoped server document and keeps MUX_CONFIG_DIR", TestTags.Positive, () =>
            {
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(AgentRuntimeEnum.Mux, 7891, scoped);
                AssertFalse(plan.EnvironmentOverrides.ContainsKey("MUX_CONFIG_DIR"), "MUX_CONFIG_DIR holds the endpoints and must not move");
                AssertEqual("mcp-servers.json", plan.FilesToWrite[0].RelativePath);
                int idx = plan.ExtraArguments.IndexOf("--mcp-config");
                AssertEqual(Path.Combine(scoped, "mcp-servers.json"), plan.ExtraArguments[idx + 1]);
                AssertTrue(plan.ExtraArguments.Contains("--strict-mcp-config"), "strict");
            }));

            // ---- Regression (ML-2.4): isolation must never hide the CLI's login ----
            cases.Add(Case("isolation_never_hides_login", "Full isolation never redirects a credential location for any runtime (host default or runtime login)", TestTags.Negative, () =>
            {
                foreach (AgentRuntimeEnum runtime in Enum.GetValues<AgentRuntimeEnum>())
                {
                    foreach (string? token in new string?[] { null, "tok_launch" })
                    {
                        CaptainLaunchIsolationPlan viaRequest = CaptainLaunchIsolationPlanner.Plan(IsolationRequest(runtime, scoped, token));
                        CaptainLaunchIsolationPlan viaOverload = CaptainLaunchIsolationPlanner.Plan(runtime, 7891, scoped, token);
                        foreach (CaptainLaunchIsolationPlan plan in new[] { viaRequest, viaOverload })
                        {
                            foreach (string variable in _CredentialLocationVariables)
                                AssertFalse(plan.EnvironmentOverrides.ContainsKey(variable), runtime + " isolation must not redirect " + variable);
                        }
                    }
                }
            }));

            cases.Add(Case("isolation_with_login_keeps_login_directory", "An isolated launch of a bound captain still runs in the login's directory (planner wins over isolation)", TestTags.Negative, () =>
            {
                string loginDirectory = Path.Combine(Path.GetTempPath(), "armada-isolation-login-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(loginDirectory);
                try
                {
                    Armada.Runtimes.Logins.RuntimeLoginEnvironmentPlanner planner = new Armada.Runtimes.Logins.RuntimeLoginEnvironmentPlanner();
                    foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Cursor, AgentRuntimeEnum.Mux })
                    {
                        Armada.Core.Models.RuntimeLogin login = new Armada.Core.Models.RuntimeLogin { Runtime = runtime, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = loginDirectory };
                        Armada.Runtimes.Logins.RuntimeLoginLaunchPlan loginPlan = planner.Plan(runtime, login);
                        CaptainThreadMcpPlanRequest request = IsolationRequest(runtime, scoped, "tok");
                        request.LoginConfigDirectory = loginPlan.ConfigDirectory;
                        CaptainLaunchIsolationPlan isolation = CaptainLaunchIsolationPlanner.Plan(request);
                        Dictionary<string, string> environment = new Dictionary<string, string>(isolation.EnvironmentOverrides);
                        foreach (KeyValuePair<string, string> kvp in loginPlan.EnvironmentOverrides) environment[kvp.Key] = kvp.Value;
                        foreach (KeyValuePair<string, string> kvp in loginPlan.EnvironmentOverrides)
                            AssertEqual(kvp.Value, environment[kvp.Key], runtime + " " + kvp.Key + " is the login's");
                    }
                }
                finally
                {
                    try { Directory.Delete(loginDirectory, true); } catch { }
                }
            }));

            // ---- Negative cases ----
            cases.Add(Case("plan_empty_for_invalid_port", "Invalid/zero port yields an empty plan", TestTags.Negative, () =>
            {
                AssertTrue(CaptainLaunchIsolationPlanner.Plan(AgentRuntimeEnum.ClaudeCode, 0, scoped).IsEmpty, "port 0 should be empty");
                AssertTrue(CaptainLaunchIsolationPlanner.Plan(AgentRuntimeEnum.ClaudeCode, -5, scoped).IsEmpty, "negative port should be empty");
                AssertTrue(CaptainLaunchIsolationPlanner.Plan(AgentRuntimeEnum.ClaudeCode, 70000, scoped).IsEmpty, "out-of-range port should be empty");
            }));

            cases.Add(Case("plan_empty_for_missing_scoped_dir", "Missing scoped directory yields an empty plan", TestTags.Negative, () =>
            {
                AssertTrue(CaptainLaunchIsolationPlanner.Plan(AgentRuntimeEnum.ClaudeCode, 7891, "").IsEmpty, "empty scoped dir should be empty");
                AssertTrue(CaptainLaunchIsolationPlanner.Plan(AgentRuntimeEnum.ClaudeCode, 7891, "   ").IsEmpty, "whitespace scoped dir should be empty");
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.CaptainLaunchIsolation",
                displayName: "Captain Launch Isolation",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static readonly string[] _CredentialLocationVariables = new string[]
        {
            "HOME", "USERPROFILE", "CODEX_HOME", "CLAUDE_CONFIG_DIR", "CLAUDE_SECURESTORAGE_CONFIG_DIR", "ANTHROPIC_CONFIG_DIR",
            "GEMINI_CLI_HOME", "MUX_CONFIG_DIR", "XDG_DATA_HOME", "XDG_CONFIG_HOME", "PI_CODING_AGENT_DIR"
        };

        private static CaptainThreadMcpPlanRequest IsolationRequest(AgentRuntimeEnum runtime, string scoped, string? token)
        {
            return new CaptainThreadMcpPlanRequest
            {
                Runtime = runtime,
                McpPort = 7891,
                ScopedConfigDirectory = scoped,
                WorkingDirectory = Path.Combine(scoped, "work"),
                SessionToken = token ?? String.Empty
            };
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.CaptainLaunchIsolation",
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
        }

        #endregion
    }
}
