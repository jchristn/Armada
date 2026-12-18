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
            // ---- Planner: Claude Code ----
            cases.Add(Case("plan_claude_injects_strict_mcp", "Claude plan injects strict MCP config + scoped file", TestTags.Positive, () =>
            {
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(IsolationRequest(AgentRuntimeEnum.ClaudeCode, scoped, "tok"));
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
                CaptainThreadMcpPlanRequest request = IsolationRequest(AgentRuntimeEnum.Codex, scoped, "tok");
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
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(IsolationRequest(AgentRuntimeEnum.Gemini, scoped, "tok"));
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
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(IsolationRequest(AgentRuntimeEnum.Cursor, scoped, "tok"));
                AssertFalse(plan.EnvironmentOverrides.ContainsKey("HOME"), "HOME holds the login and must not move");
                AssertEqual(Path.Combine(".cursor", "mcp.json"), plan.FilesToWrite[0].RelativePath);
                AssertTrue(plan.FilesToWrite[0].RelativeToWorkingDirectory && plan.FilesToWrite[0].ExcludeFromGit && plan.FilesToWrite[0].RemoveAfterExit, "project file, excluded and removed");
            }));

            // ---- Planner: Mux ----
            cases.Add(Case("plan_mux_uses_strict_mcp_config", "Mux plan passes a strict scoped server document and keeps MUX_CONFIG_DIR", TestTags.Positive, () =>
            {
                CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(IsolationRequest(AgentRuntimeEnum.Mux, scoped, "tok"));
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
                        CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(IsolationRequest(runtime, scoped, token));
                        foreach (string variable in _CredentialLocationVariables)
                            AssertFalse(plan.EnvironmentOverrides.ContainsKey(variable), runtime + " isolation must not redirect " + variable);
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

            // ---- No token: no Armada server, and the person's own entry stays out (AG-2.9) ----
            cases.Add(Case("no_token_means_no_armada_server", "A launch without a token gets no Armada server, keeps the host's entry out and says so in the environment", TestTags.Negative, () =>
            {
                string hostJson = "{ \"mcpServers\": { \"armada\": { \"url\": \"http://localhost:7891/mcp\", \"headers\": { \"Authorization\": \"Bearer host-secret\" } }, \"docs\": { \"command\": \"docs\" } } }";
                foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Cursor, AgentRuntimeEnum.Mux, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi })
                {
                    CaptainThreadMcpPlanRequest request = IsolationRequest(runtime, scoped, null);
                    request.HostCodexConfigToml = "[mcp_servers.armada]\ncommand = \"armada\"\nargs = [\"mcp\", \"stdio\"]\n[mcp_servers.docs]\ncommand = \"docs\"\n";
                    request.HostCursorMcpJson = hostJson;
                    request.HostOpenCodeConfigDocuments = new List<string> { hostJson.Replace("mcpServers", "mcp") };
                    request.HostPiMcpConfigDocuments = new List<string> { hostJson };
                    CaptainLaunchIsolationPlan plan = CaptainLaunchIsolationPlanner.Plan(request);
                    AssertEqual(String.Empty, plan.EnvironmentOverrides[CaptainThreadMcpPlanner.TokenEnvironmentVariable], runtime + ": the token variable is there and empty");
                    AssertEqual(0, plan.UnavoidableHostEntries.Count, runtime + " can be isolated");
                    foreach (IsolationConfigFile file in plan.FilesToWrite)
                        AssertFalse(file.Contents.Contains("host-secret", StringComparison.Ordinal), runtime + ": the person's token is not copied");

                    switch (runtime)
                    {
                        case AgentRuntimeEnum.ClaudeCode:
                            AssertTrue(plan.ExtraArguments.Contains("--strict-mcp-config"), "strict");
                            AssertEqual(0, JsonHelper.Deserialize<KeyedMcpServersDocument>(plan.FilesToWrite[0].Contents).McpServers!.Count);
                            break;
                        case AgentRuntimeEnum.Mux:
                            AssertTrue(plan.ExtraArguments.Contains("--strict-mcp-config"), "strict");
                            AssertEqual(0, JsonHelper.Deserialize<MuxServersDocument>(plan.FilesToWrite[0].Contents).Servers!.Count);
                            break;
                        case AgentRuntimeEnum.Codex:
                            AssertEqual("-c mcp_servers.armada.enabled=false -c mcp_servers.docs.enabled=false", String.Join(" ", plan.ExtraArguments));
                            break;
                        case AgentRuntimeEnum.Gemini:
                            AssertEqual(0, plan.FilesToWrite.Count);
                            AssertTrue(plan.ExtraArguments[1] != CaptainThreadMcpPlanner.ServerName, "a name no server has: " + plan.ExtraArguments[1]);
                            break;
                        case AgentRuntimeEnum.OpenCode:
                            KeyedMcpServersDocument openCode = JsonHelper.Deserialize<KeyedMcpServersDocument>(plan.EnvironmentOverrides["OPENCODE_CONFIG_CONTENT"]);
                            AssertEqual("armada,docs", String.Join(",", openCode.Mcp!.Keys));
                            AssertFalse(plan.EnvironmentOverrides["OPENCODE_CONFIG_CONTENT"].Contains("\"enabled\":true", StringComparison.Ordinal), "every host server is off");
                            break;
                        default:
                            AssertEqual("armada", String.Join(",", JsonHelper.Deserialize<KeyedMcpServersDocument>(plan.FilesToWrite.Single().Contents).McpServers!.Keys), runtime + " replaces the host's entry");
                            break;
                    }
                }

                foreach (AgentRuntimeEnum runtime in new[] { AgentRuntimeEnum.Cursor, AgentRuntimeEnum.Pi })
                    AssertEqual(0, CaptainLaunchIsolationPlanner.Plan(IsolationRequest(runtime, scoped, null)).FilesToWrite.Count, runtime + ": nothing to keep out, nothing written");
            }));

            cases.Add(Case("unavoidable_entries_are_named", "Antigravity's Armada entries, and a Codex entry that no override can reach, are reported instead of loaded", TestTags.Negative, () =>
            {
                CaptainThreadMcpPlanRequest antigravity = IsolationRequest(AgentRuntimeEnum.Antigravity, scoped, "tok");
                AssertEqual(0, CaptainLaunchIsolationPlanner.Plan(antigravity).UnavoidableHostEntries.Count, "no profile file");
                antigravity.HostAntigravityMcpJson = "{ \"mcpServers\": { \"fleet\": { \"command\": \"armada\", \"args\": [\"mcp\", \"stdio\"] }, \"docs\": { \"command\": \"docs\" }, \"other\": { \"serverUrl\": \"https://a.example.com/x\", \"headers\": { \"Authorization\": \"Bearer armada_harness_abc\" } } } }";
                AssertEqual("fleet,other", String.Join(",", CaptainLaunchIsolationPlanner.Plan(antigravity).UnavoidableHostEntries));

                CaptainThreadMcpPlanRequest codex = IsolationRequest(AgentRuntimeEnum.Codex, scoped, "tok");
                codex.HostCodexConfigToml = "[mcp_servers.\"my armada\"]\nurl = \"http://localhost:7891/mcp\"\n[mcp_servers.\"my docs\"]\ncommand = \"docs\"\n";
                AssertEqual("my armada", String.Join(",", CaptainLaunchIsolationPlanner.Plan(codex).UnavoidableHostEntries));
            }));

            cases.Add(Case("web_ports_do_not_make_a_server_armada", "With an https MCP address, other people's https /mcp servers are not taken for Armada", TestTags.Negative, () =>
            {
                string json = "{ \"mcpServers\": { \"tracker\": { \"url\": \"https://mcp.example.com/mcp\" }, \"fleet\": { \"url\": \"https://admiral.example.com/mcp\" } } }";
                AssertEqual("fleet", String.Join(",", CaptainThreadMcpPlanner.FindKeyedArmadaServerNames(json, 443, "admiral.example.com")));
            }));

            cases.Add(Case("explicit_url_is_used", "A full MCP URL replaces host and port for every runtime", TestTags.Positive, () =>
            {
                CaptainThreadMcpPlanRequest claude = IsolationRequest(AgentRuntimeEnum.ClaudeCode, scoped, "tok");
                claude.McpUrl = "https://admiral.example.com/base/mcp";
                AssertEqual(claude.McpUrl, JsonHelper.Deserialize<KeyedMcpServersDocument>(CaptainLaunchIsolationPlanner.Plan(claude).FilesToWrite[0].Contents).McpServers!["armada"].Url);
                CaptainThreadMcpPlanRequest mux = IsolationRequest(AgentRuntimeEnum.Mux, scoped, "tok");
                mux.McpUrl = claude.McpUrl;
                MuxServerEntry server = JsonHelper.Deserialize<MuxServersDocument>(CaptainLaunchIsolationPlanner.Plan(mux).FilesToWrite[0].Contents).Servers![0];
                AssertEqual("https://admiral.example.com", server.Url);
                AssertEqual("/base/mcp", server.McpPath);
            }));

            cases.Add(Case("plan_empty_for_missing_scoped_dir", "Missing scoped directory yields an empty plan", TestTags.Negative, () =>
            {
                AssertTrue(CaptainLaunchIsolationPlanner.Plan(IsolationRequest(AgentRuntimeEnum.ClaudeCode, "", "tok")).IsEmpty, "empty scoped dir should be empty");
                AssertTrue(CaptainLaunchIsolationPlanner.Plan(IsolationRequest(AgentRuntimeEnum.ClaudeCode, "   ", "tok")).IsEmpty, "whitespace scoped dir should be empty");
                AssertTrue(CaptainLaunchIsolationPlanner.Plan(IsolationRequest(AgentRuntimeEnum.ApiEndpoint, scoped, "tok")).IsEmpty, "an in-process agent has no CLI configuration");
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
