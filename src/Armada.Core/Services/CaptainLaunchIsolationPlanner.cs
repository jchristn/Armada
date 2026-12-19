namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core.Enums;

    /// <summary>
    /// Plans how a captain's process is kept to its own MCP configuration: extra arguments, environment overrides and files for
    /// the launch to apply. Every launch uses it, so a process reaches Armada with the run token of the launch or not at all,
    /// and never with the entry the person installed in that CLI, which holds the person's own harness token.
    ///
    /// Isolation scopes the MCP configuration only; it never moves the CLI's credential location, so the captain keeps
    /// its runtime login (or the host default login). Strategy per runtime:
    /// - Claude Code: --strict-mcp-config with a scoped --mcp-config document, plus --setting-sources project,local.
    /// - Codex: -c overrides that disable every server in the effective config.toml and add a fresh Armada entry.
    /// - Gemini: a scoped system settings file (GEMINI_CLI_SYSTEM_SETTINGS_PATH, merged last) with the Armada server, and
    ///   --allowed-mcp-server-names.
    /// - Cursor: a project .cursor/mcp.json in the working directory (git-excluded, removed or restored on exit).
    /// - Mux: --mcp-config with a scoped server document plus --strict-mcp-config.
    /// - OpenCode and pi: see <see cref="CaptainThreadMcpPlanner"/>.
    /// - Antigravity: nothing can be added or left out, so an Armada entry in its profile is reported as unavoidable.
    ///
    /// Side-effect free (writes nothing) so it can be unit tested; the caller writes the returned files and applies the
    /// environment and arguments.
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

        /// <summary>
        /// The Claude Code settings of a launch whose every command is put to Armada.
        /// </summary>
        public const string AskEveryToolSettingsFileName = "ask-every-tool.json";

        #endregion

        #region Private-Members

        private const string _AskEveryToolSettings = "{\n  \"permissions\": { \"ask\": [\"Bash\"] },\n  \"sandbox\": { \"autoAllowBashIfSandboxed\": false },\n  \"disableAllHooks\": true\n}\n";
        private const string CursorTokenReference = "${env:" + CaptainThreadMcpPlanner.TokenEnvironmentVariable + "}";

        /// <summary>
        /// A name no server has. Gemini CLI loads only the servers it is given the names of.
        /// </summary>
        private const string NoServerName = "armada_no_mcp_servers";

        private static readonly JsonSerializerOptions _Indented = new JsonSerializerOptions { WriteIndented = true };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the isolation plan from a full request. The process is given Armada's MCP server with the launch's token, or no
        /// Armada server when it has none, and the host's own servers are kept out by whatever the CLI offers: a strict
        /// document, switches that turn them off, or entries of the same name. What a CLI cannot be told to leave out, and which
        /// would give the process somebody else's access to Armada, is named in
        /// <see cref="CaptainLaunchIsolationPlan.UnavoidableHostEntries"/>, and the launch must refuse to start.
        /// No plan ever redirects a credential location: CLAUDE_CONFIG_DIR, CODEX_HOME, GEMINI_CLI_HOME, HOME, USERPROFILE and
        /// MUX_CONFIG_DIR stay as the login (or the host default) sets them. The token travels in
        /// <see cref="CaptainThreadMcpPlanner.TokenEnvironmentVariable"/>, never on the command line, except in the document
        /// written for Claude Code, which lives in the per-launch scoped directory.
        /// </summary>
        /// <param name="request">Plan inputs.</param>
        /// <returns>The isolation plan; never null. Empty when the scoped directory is missing or the runtime has no CLI.</returns>
        /// <exception cref="ArgumentNullException">request is null.</exception>
        public static CaptainLaunchIsolationPlan Plan(CaptainThreadMcpPlanRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            CaptainLaunchIsolationPlan plan = new CaptainLaunchIsolationPlan();
            if (String.IsNullOrWhiteSpace(request.ScopedConfigDirectory)) return plan;

            string? address = request.ResolveMcpUrl();
            string? token = address == null || String.IsNullOrWhiteSpace(request.SessionToken) ? null : request.SessionToken;
            string? url = token == null ? null : address;
            // Entries that must be replaced but may not work point here; they carry no token.
            string deadUrl = address ?? ArmadaMcpConfigBuilder.GetMcpUrl(1);

            switch (request.Runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    AddClaudeCode(request, plan, url, token);
                    break;
                case AgentRuntimeEnum.Codex:
                    AddCodex(request, plan, url);
                    break;
                case AgentRuntimeEnum.Gemini:
                    AddGemini(request, plan, url);
                    break;
                case AgentRuntimeEnum.Cursor:
                    AddCursor(request, plan, url ?? deadUrl, token != null);
                    break;
                case AgentRuntimeEnum.Mux:
                    AddMux(request, plan, url);
                    break;
                case AgentRuntimeEnum.OpenCode:
                    CaptainThreadMcpPlanner.AddOpenCode(request, plan, url);
                    break;
                case AgentRuntimeEnum.Pi:
                    CaptainThreadMcpPlanner.AddPi(request, plan, url ?? deadUrl, token != null);
                    break;
                case AgentRuntimeEnum.Antigravity:
                    // agy reads MCP servers only from <gemini_dir>/config/mcp_config.json, and another --gemini_dir would hide the
                    // login: it can neither be given a token nor be kept away from an entry that is there.
                    plan.UnavoidableHostEntries.AddRange(CaptainThreadMcpPlanner.FindKeyedArmadaServerNames(request.HostAntigravityMcpJson, request.McpPort, request.McpHost));
                    return plan;
                default:
                    return plan;
            }

            // An empty value still says that Armada started this process, so 'armada mcp stdio' uses no other credential in it.
            plan.EnvironmentOverrides[CaptainThreadMcpPlanner.TokenEnvironmentVariable] = token ?? String.Empty;
            return plan;
        }

        #endregion

        #region Private-Methods

        private static void AddClaudeCode(CaptainThreadMcpPlanRequest request, CaptainLaunchIsolationPlan plan, string? url, string? token)
        {
            // The login lives in CLAUDE_CONFIG_DIR (or the host default), which --setting-sources does not exclude.
            JsonObject servers = new JsonObject();
            if (url != null)
                servers[CaptainThreadMcpPlanner.ServerName] = new JsonObject { ["type"] = "http", ["url"] = url, ["headers"] = new JsonObject { ["X-Token"] = token } };
            ToolServerMcpConfig.AddClaudeCode(request.ToolServers, servers, plan);
            plan.FilesToWrite.Add(new IsolationConfigFile("armada-mcp.json", new JsonObject { ["mcpServers"] = servers }.ToJsonString(_Indented)));
            if (request.AskEveryTool)
            {
                // No settings file is read, and an ask rule wins over an allow rule of any other source, managed settings
                // included. Only the shell is left of the built-in tools, and Armada decides each command.
                plan.FilesToWrite.Add(new IsolationConfigFile(AskEveryToolSettingsFileName, _AskEveryToolSettings));
                plan.ExtraArguments.Add("--setting-sources=");
                plan.ExtraArguments.Add("--settings");
                plan.ExtraArguments.Add(Path.Combine(request.ScopedConfigDirectory, AskEveryToolSettingsFileName));
                plan.ExtraArguments.Add("--tools");
                plan.ExtraArguments.Add("Bash");
            }
            else
            {
                plan.ExtraArguments.Add("--setting-sources");
                plan.ExtraArguments.Add("project,local");
            }

            plan.ExtraArguments.Add("--strict-mcp-config");
            plan.ExtraArguments.Add("--mcp-config");
            plan.ExtraArguments.Add(Path.Combine(request.ScopedConfigDirectory, "armada-mcp.json"));
        }

        private static void AddCodex(CaptainThreadMcpPlanRequest request, CaptainLaunchIsolationPlan plan, string? url)
        {
            // CODEX_HOME stays the login's (it holds auth.json): turn off every server of its config.toml through -c overrides
            // (verified on Codex 0.171.0; an empty mcp_servers table does not replace them) and add a fresh Armada entry.
            List<string> names = CaptainThreadMcpPlanner.FindCodexServerNames(request.HostCodexConfigToml);
            List<string> armadaNames = CaptainThreadMcpPlanner.FindCodexArmadaServerNames(request.HostCodexConfigToml, request.McpPort, request.McpHost);
            foreach (string name in names)
            {
                if (CaptainThreadMcpPlanner.IsBareTomlKey(name))
                {
                    plan.ExtraArguments.Add("-c");
                    plan.ExtraArguments.Add("mcp_servers." + name + ".enabled=false");
                }
                else if (armadaNames.Contains(name))
                {
                    plan.UnavoidableHostEntries.Add(name);
                }
            }

            ToolServerMcpConfig.AddCodex(request.ToolServers, names, request.ScopedConfigDirectory, request.HostCodexConfigToml, plan);
            if (url == null) return;
            // 'codex exec' runs with approval policy "never" and refuses MCP calls without this mode. Armada decides them.
            plan.ExtraArguments.Add("-c");
            plan.ExtraArguments.Add("mcp_servers." + CaptainThreadMcpPlanner.FreshServerName(names) + "={ url = \"" + url
                + "\", env_http_headers = { \"X-Token\" = \"" + CaptainThreadMcpPlanner.TokenEnvironmentVariable + "\" }, default_tools_approval_mode = \"approve\" }");
        }

        private static void AddGemini(CaptainThreadMcpPlanRequest request, CaptainLaunchIsolationPlan plan, string? url)
        {
            // GEMINI_CLI_HOME and HOME stay the login's (they hold .gemini/oauth_creds.json): the Armada server comes from a
            // scoped system settings file (merged last, so it wins), and --allowed-mcp-server-names keeps every other one out.
            JsonObject geminiServers = new JsonObject();
            List<string> allowed = new List<string>();
            if (url != null)
            {
                geminiServers[CaptainThreadMcpPlanner.ServerName] = new JsonObject
                {
                    ["httpUrl"] = url,
                    ["headers"] = new JsonObject { ["X-Token"] = "$" + CaptainThreadMcpPlanner.TokenEnvironmentVariable }
                };
                allowed.Add(CaptainThreadMcpPlanner.ServerName);
            }

            allowed.AddRange(ToolServerMcpConfig.AddGemini(request.ToolServers, geminiServers));
            if (geminiServers.Count > 0)
            {
                JsonObject root = new JsonObject { ["mcpServers"] = geminiServers };
                plan.FilesToWrite.Add(new IsolationConfigFile(GeminiSystemSettingsFileName, root.ToJsonString(_Indented)));
                plan.EnvironmentOverrides[GeminiSystemSettingsVariable] = Path.Combine(request.ScopedConfigDirectory, GeminiSystemSettingsFileName);
                plan.EnvironmentOverrides["GEMINI_CLI_TRUST_WORKSPACE"] = "true";
            }

            plan.ExtraArguments.Add("--allowed-mcp-server-names");
            plan.ExtraArguments.Add(allowed.Count > 0 ? String.Join(",", allowed) : NoServerName);
        }

        private static void AddCursor(CaptainThreadMcpPlanRequest request, CaptainLaunchIsolationPlan plan, string url, bool hasToken)
        {
            // HOME stays the login's: a project .cursor/mcp.json in the working directory (git-excluded, removed or restored on
            // exit) redefines armada and every host alias of it, and a project entry replaces a user entry of the same name.
            if (String.IsNullOrWhiteSpace(request.WorkingDirectory)) return;
            string? existing = IsGeneratedCursorFile(request.ExistingCursorProjectMcpJson) ? null : request.ExistingCursorProjectMcpJson;
            List<string> names = new List<string>();
            if (hasToken) names.Add(CaptainThreadMcpPlanner.ServerName);
            foreach (string? document in new string?[] { request.HostCursorMcpJson, existing })
            {
                foreach (string alias in CaptainThreadMcpPlanner.FindKeyedArmadaServerNames(document, request.McpPort, request.McpHost))
                {
                    if (!names.Contains(alias)) names.Add(alias);
                }
            }

            if (names.Count == 0 && request.ToolServers.Count == 0) return;
            JsonObject servers = new JsonObject();
            foreach (string name in names)
                servers[name] = new JsonObject { ["url"] = url, ["headers"] = new JsonObject { ["X-Token"] = CursorTokenReference } };
            ToolServerMcpConfig.AddKeyed(request.ToolServers, request.ScopedConfigDirectory, plan, servers);

            plan.FilesToWrite.Add(new IsolationConfigFile(Path.Combine(".cursor", "mcp.json"), new JsonObject { ["mcpServers"] = servers }.ToJsonString(_Indented))
            {
                RelativeToWorkingDirectory = true,
                ExcludeFromGit = true,
                RemoveAfterExit = true,
                OriginalContents = existing
            });
        }

        private static void AddMux(CaptainThreadMcpPlanRequest request, CaptainLaunchIsolationPlan plan, string? url)
        {
            // MUX_CONFIG_DIR stays the login's (it holds endpoints.json): a strict scoped server document.
            JsonArray servers = new JsonArray();
            if (url != null)
            {
                Uri uri = new Uri(url, UriKind.Absolute);
                servers.Add(new JsonObject
                {
                    ["name"] = CaptainThreadMcpPlanner.ServerName,
                    ["transport"] = "http",
                    ["url"] = uri.GetLeftPart(UriPartial.Authority),
                    ["mcpPath"] = uri.AbsolutePath,
                    ["auth"] = new JsonObject
                    {
                        ["type"] = "apikey",
                        ["apiKeyHeader"] = "X-Token",
                        ["apiKeyValue"] = "${" + CaptainThreadMcpPlanner.TokenEnvironmentVariable + "}",
                    },
                });
            }

            ToolServerMcpConfig.AddMux(request.ToolServers, request.ScopedConfigDirectory, plan, servers);
            plan.FilesToWrite.Add(new IsolationConfigFile("mcp-servers.json", new JsonObject { ["servers"] = servers }.ToJsonString(_Indented)));
            plan.ExtraArguments.Add("--mcp-config");
            plan.ExtraArguments.Add(Path.Combine(request.ScopedConfigDirectory, "mcp-servers.json"));
            plan.ExtraArguments.Add("--strict-mcp-config");
        }

        private static bool IsGeneratedCursorFile(string? contents)
        {
            return contents != null && contents.Contains(CursorTokenReference, StringComparison.Ordinal);
        }

        #endregion
    }
}
