namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core.Enums;

    /// <summary>
    /// Pure planner that, for a given runtime, produces the steps to launch a captain in an isolated agent
    /// configuration: what extra CLI arguments to append, what environment overrides to apply, and what
    /// scoped configuration files to write so the agent reaches only the Armada MCP server.
    ///
    /// Isolation scopes the MCP configuration only; it never moves the CLI's credential location, so the captain keeps
    /// its runtime login (or the host default login). Strategy per runtime:
    /// - Claude Code: --strict-mcp-config + an injected --mcp-config file (strict ignores host servers, so
    ///   the Armada server must be supplied explicitly) plus --setting-sources project,local.
    /// - Codex: -c overrides that disable every server in the effective config.toml and add a fresh Armada entry.
    /// - Gemini: a scoped system settings file (GEMINI_CLI_SYSTEM_SETTINGS_PATH, merged last) with the Armada server and
    ///   --allowed-mcp-server-names armada.
    /// - Cursor: a project .cursor/mcp.json in the working directory (git-excluded, removed or restored on exit).
    /// - Mux: --mcp-config with a scoped server document plus --strict-mcp-config.
    ///
    /// Side-effect free (writes nothing) so it can be unit tested in isolation; the caller materializes the
    /// returned files and applies the environment/arguments.
    /// </summary>
    public static class CaptainLaunchIsolationPlanner
    {
        #region Public-Members

        /// <summary>
        /// Environment variable Gemini CLI reads for its system settings file (verified on Gemini CLI 0.68.0).
        /// </summary>
        public const string GeminiSystemSettingsVariable = "GEMINI_CLI_SYSTEM_SETTINGS_PATH";

        /// <summary>
        /// File name of the scoped Gemini system settings file inside the per-launch directory.
        /// </summary>
        public const string GeminiSystemSettingsFileName = "gemini-system-settings.json";

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Indented = new JsonSerializerOptions { WriteIndented = true };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the isolation plan for a runtime. Returns an empty plan (nothing to apply) when isolation
        /// cannot be expressed for the runtime or when the MCP port is invalid.
        /// </summary>
        /// <param name="runtime">The captain's runtime.</param>
        /// <param name="mcpPort">The Admiral MCP port (must be positive).</param>
        /// <param name="scopedConfigDirectory">Absolute path to the per-launch scoped configuration directory.</param>
        /// <returns>The isolation plan; never null.</returns>
        public static CaptainLaunchIsolationPlan Plan(AgentRuntimeEnum runtime, int mcpPort, string scopedConfigDirectory)
        {
            return Plan(runtime, mcpPort, scopedConfigDirectory, null);
        }

        /// <summary>
        /// Build the isolation plan for a runtime, optionally binding the scoped Armada MCP connection to a session token
        /// (sent as an X-Token header) so the agent's tool calls reach Armada as that caller. Mux carries the token as API-key
        /// authentication in its server document. OpenCode and Pi have no isolation plan (see <see cref="CarriesSessionToken"/>).
        /// </summary>
        /// <param name="runtime">The captain's runtime.</param>
        /// <param name="mcpPort">The Admiral MCP port (must be positive).</param>
        /// <param name="scopedConfigDirectory">Absolute path to the per-launch scoped configuration directory.</param>
        /// <param name="mcpSessionToken">Session token for the scoped MCP connection, or null.</param>
        /// <returns>The isolation plan; never null.</returns>
        public static CaptainLaunchIsolationPlan Plan(AgentRuntimeEnum runtime, int mcpPort, string scopedConfigDirectory, string? mcpSessionToken)
        {
            return Plan(runtime, mcpPort, scopedConfigDirectory, mcpSessionToken, ArmadaMcpConfigBuilder.DefaultHost);
        }

        /// <summary>
        /// Build the isolation plan for a runtime against an Armada MCP listener reached at a specific client host (see
        /// <see cref="ArmadaMcpConfigBuilder.ClientHostFor"/>), optionally binding the connection to a session token.
        /// </summary>
        /// <param name="runtime">The captain's runtime.</param>
        /// <param name="mcpPort">The Admiral MCP port (must be positive).</param>
        /// <param name="scopedConfigDirectory">Absolute path to the per-launch scoped configuration directory.</param>
        /// <param name="mcpSessionToken">Session token for the scoped MCP connection, or null.</param>
        /// <param name="mcpHost">Host placed in the generated MCP URLs; empty means localhost.</param>
        /// <returns>The isolation plan; never null.</returns>
        public static CaptainLaunchIsolationPlan Plan(AgentRuntimeEnum runtime, int mcpPort, string scopedConfigDirectory, string? mcpSessionToken, string mcpHost)
        {
            CaptainThreadMcpPlanRequest request = new CaptainThreadMcpPlanRequest
            {
                Runtime = runtime,
                McpPort = mcpPort,
                McpHost = mcpHost,
                ScopedConfigDirectory = scopedConfigDirectory,
                SessionToken = mcpSessionToken ?? String.Empty
            };
            return Plan(request);
        }

        /// <summary>
        /// Build the isolation plan from a full request: the runtime, MCP port and host, the per-launch scoped directory, the
        /// optional session token, the working directory (Cursor's project configuration goes there), and what the runtime
        /// read from the host client configuration (the Codex <c>config.toml</c> of the login or host default, whose servers
        /// are disabled). No plan ever redirects a credential location: CLAUDE_CONFIG_DIR, CODEX_HOME, GEMINI_CLI_HOME, HOME,
        /// USERPROFILE and MUX_CONFIG_DIR stay as the login (or the host default) sets them (ML-2.4). A session token travels
        /// in <see cref="CaptainThreadMcpPlanner.TokenEnvironmentVariable"/>, never on the command line, except in the Claude
        /// Code and Mux server documents, which live in the per-launch scoped directory.
        /// </summary>
        /// <param name="request">Plan inputs.</param>
        /// <returns>The isolation plan; never null. Empty when the port or scoped directory is invalid.</returns>
        /// <exception cref="ArgumentNullException">request is null.</exception>
        public static CaptainLaunchIsolationPlan Plan(CaptainThreadMcpPlanRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            string host = String.IsNullOrWhiteSpace(request.McpHost) ? ArmadaMcpConfigBuilder.DefaultHost : request.McpHost;
            int mcpPort = request.McpPort;
            string scopedConfigDirectory = request.ScopedConfigDirectory;
            string? mcpSessionToken = String.IsNullOrEmpty(request.SessionToken) ? null : request.SessionToken;
            CaptainLaunchIsolationPlan plan = new CaptainLaunchIsolationPlan();
            if (mcpPort <= 0 || mcpPort > 65535) return plan;
            if (String.IsNullOrWhiteSpace(scopedConfigDirectory)) return plan;
            string url = ArmadaMcpConfigBuilder.GetMcpUrl(mcpPort, host);

            switch (request.Runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    {
                        // The login lives in CLAUDE_CONFIG_DIR (or the host default), which --setting-sources does not exclude.
                        plan.FilesToWrite.Add(new IsolationConfigFile("armada-mcp.json", ArmadaMcpConfigBuilder.BuildKeyedMcpServersJson(mcpPort, mcpSessionToken, host)));
                        string mcpConfigPath = Path.Combine(scopedConfigDirectory, "armada-mcp.json");
                        plan.ExtraArguments.Add("--setting-sources");
                        plan.ExtraArguments.Add("project,local");
                        plan.ExtraArguments.Add("--strict-mcp-config");
                        plan.ExtraArguments.Add("--mcp-config");
                        plan.ExtraArguments.Add(mcpConfigPath);
                        break;
                    }
                case AgentRuntimeEnum.Codex:
                    {
                        // CODEX_HOME stays the login's (it holds auth.json): disable every server of its config.toml through
                        // -c overrides (verified on Codex 0.171.0; an empty mcp_servers table does not replace them) and add a
                        // fresh Armada entry.
                        List<string> names = CaptainThreadMcpPlanner.FindCodexServerNames(request.HostCodexConfigToml);
                        foreach (string name in names)
                        {
                            if (!CaptainThreadMcpPlanner.IsBareTomlKey(name)) continue;
                            plan.ExtraArguments.Add("-c");
                            plan.ExtraArguments.Add("mcp_servers." + name + ".enabled=false");
                        }

                        string fresh = CaptainThreadMcpPlanner.FreshServerName(names);
                        string entry = "{ url = \"" + url + "\"";
                        if (mcpSessionToken != null)
                        {
                            entry += ", env_http_headers = { \"X-Token\" = \"" + CaptainThreadMcpPlanner.TokenEnvironmentVariable + "\" }";
                            plan.EnvironmentOverrides[CaptainThreadMcpPlanner.TokenEnvironmentVariable] = mcpSessionToken;
                        }
                        entry += " }";
                        plan.ExtraArguments.Add("-c");
                        plan.ExtraArguments.Add("mcp_servers." + fresh + "=" + entry);
                        break;
                    }
                case AgentRuntimeEnum.Gemini:
                    {
                        // GEMINI_CLI_HOME and HOME stay the login's (they hold .gemini/oauth_creds.json): the Armada server comes
                        // from a scoped system settings file (merged last, so it wins), and --allowed-mcp-server-names keeps
                        // every other server out.
                        JsonObject server = new JsonObject { ["httpUrl"] = url };
                        if (mcpSessionToken != null)
                        {
                            server["headers"] = new JsonObject { ["X-Token"] = "$" + CaptainThreadMcpPlanner.TokenEnvironmentVariable };
                            plan.EnvironmentOverrides[CaptainThreadMcpPlanner.TokenEnvironmentVariable] = mcpSessionToken;
                        }
                        JsonObject root = new JsonObject { ["mcpServers"] = new JsonObject { [CaptainThreadMcpPlanner.ServerName] = server } };
                        plan.FilesToWrite.Add(new IsolationConfigFile(GeminiSystemSettingsFileName, root.ToJsonString(_Indented)));
                        plan.EnvironmentOverrides[GeminiSystemSettingsVariable] = Path.Combine(scopedConfigDirectory, GeminiSystemSettingsFileName);
                        plan.EnvironmentOverrides["GEMINI_CLI_TRUST_WORKSPACE"] = "true";
                        plan.ExtraArguments.Add("--allowed-mcp-server-names");
                        plan.ExtraArguments.Add(CaptainThreadMcpPlanner.ServerName);
                        break;
                    }
                case AgentRuntimeEnum.Cursor:
                    {
                        // HOME stays the login's: a project .cursor/mcp.json in the working directory (git-excluded, removed or
                        // restored on exit) redefines armada and every host alias of it as the scoped server.
                        if (String.IsNullOrWhiteSpace(request.WorkingDirectory)) return plan;
                        List<string> names = new List<string> { CaptainThreadMcpPlanner.ServerName };
                        foreach (string alias in CaptainThreadMcpPlanner.FindKeyedArmadaServerNames(request.HostCursorMcpJson, mcpPort, host))
                        {
                            if (!names.Contains(alias)) names.Add(alias);
                        }

                        JsonObject servers = new JsonObject();
                        foreach (string name in names)
                        {
                            JsonObject entry = new JsonObject { ["url"] = url };
                            if (mcpSessionToken != null) entry["headers"] = new JsonObject { ["X-Token"] = "${env:" + CaptainThreadMcpPlanner.TokenEnvironmentVariable + "}" };
                            servers[name] = entry;
                        }

                        if (mcpSessionToken != null) plan.EnvironmentOverrides[CaptainThreadMcpPlanner.TokenEnvironmentVariable] = mcpSessionToken;
                        JsonObject root = new JsonObject { ["mcpServers"] = servers };
                        plan.FilesToWrite.Add(new IsolationConfigFile(Path.Combine(".cursor", "mcp.json"), root.ToJsonString(_Indented))
                        {
                            RelativeToWorkingDirectory = true,
                            ExcludeFromGit = true,
                            RemoveAfterExit = true,
                            OriginalContents = request.ExistingCursorProjectMcpJson
                        });
                        break;
                    }
                case AgentRuntimeEnum.Mux:
                    {
                        // MUX_CONFIG_DIR stays the login's (it holds endpoints.json): a strict scoped server document.
                        plan.FilesToWrite.Add(new IsolationConfigFile("mcp-servers.json", BuildMuxServersJson(mcpPort, host, mcpSessionToken)));
                        plan.ExtraArguments.Add("--mcp-config");
                        plan.ExtraArguments.Add(Path.Combine(scopedConfigDirectory, "mcp-servers.json"));
                        plan.ExtraArguments.Add("--strict-mcp-config");
                        break;
                    }
                case AgentRuntimeEnum.Antigravity:
                    // agy reads MCP servers only from <gemini_dir>/config/mcp_config.json. A scoped --gemini_dir would also
                    // move the login's profile (and its file token), so isolation is not expressed for agy yet.
                    break;
                default:
                    break;
            }

            return plan;
        }

        /// <summary>
        /// True when <see cref="Plan(AgentRuntimeEnum, int, string, string?, string)"/> binds a session token for this
        /// runtime. A token launch with full isolation for any other runtime (OpenCode and Pi, which have no isolation plan) must
        /// use the per-invocation binding of <see cref="CaptainThreadMcpPlanner"/> instead, so it is never launched without
        /// its token.
        /// </summary>
        /// <param name="runtime">The captain's runtime.</param>
        /// <returns>True when the isolation plan carries the token.</returns>
        public static bool CarriesSessionToken(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                case AgentRuntimeEnum.Codex:
                case AgentRuntimeEnum.Gemini:
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.Mux:
                    return true;
                case AgentRuntimeEnum.Antigravity:
                    return false;
                default:
                    return false;
            }
        }

        #endregion

        #region Private-Methods

        private static string BuildMuxServersJson(int mcpPort, string host, string? mcpSessionToken)
        {
            if (String.IsNullOrWhiteSpace(mcpSessionToken)) return ArmadaMcpConfigBuilder.BuildMuxServersJson(mcpPort, host);

            // The scoped document lives in a per-launch directory deleted on exit, like the Claude Code and Codex files
            // that carry the token as a literal header.
            JsonObject server = new JsonObject
            {
                ["name"] = CaptainThreadMcpPlanner.ServerName,
                ["transport"] = "http",
                ["url"] = ArmadaMcpConfigBuilder.GetMcpBaseUrl(mcpPort, host),
                ["mcpPath"] = "/mcp",
                ["auth"] = new JsonObject
                {
                    ["type"] = "apikey",
                    ["apiKeyHeader"] = "X-Token",
                    ["apiKeyValue"] = mcpSessionToken,
                },
            };
            JsonObject root = new JsonObject { ["servers"] = new JsonArray(server) };
            return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        #endregion
    }
}
