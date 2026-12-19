namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a launch knows about the MCP entries a person has in their own CLI configuration: which of them reach Armada, and
    /// which name is free for the entry of this launch. Also plans the two runtimes that take the whole configuration of a
    /// launch in one document of their own (OpenCode, pi); <see cref="CaptainLaunchIsolationPlanner"/> plans every runtime and
    /// is what a launch calls.
    /// - OpenCode (1.18): <c>OPENCODE_CONFIG_CONTENT</c> (merged over the user's configuration) disables every host entry and
    ///   adds a fresh remote one. OpenCode deep-merges entries, so a host entry is never reused.
    /// - pi (1.4.0): a project <c>.pi/mcp.json</c> in the working directory redefines <c>armada</c> and every host Armada alias
    ///   as the scoped http server with deferred tool exposure, and <c>--approve</c> makes the headless run load it. The file
    ///   is git-excluded and removed (or a file it replaced restored) when the process exits.
    /// The token travels in <see cref="TokenEnvironmentVariable"/> and the configuration refers to it, so it is neither on disk
    /// nor on the command line. A launch with no token sets the variable empty.
    /// </summary>
    public static class CaptainThreadMcpPlanner
    {
        #region Public-Members

        /// <summary>
        /// Environment variable that carries the run token to the captain process.
        /// </summary>
        public const string TokenEnvironmentVariable = "ARMADA_MCP_TOKEN";

        /// <summary>
        /// Environment variable carrying the Armada MCP URL to a pi launch, read by Armada's pi permission gate extension.
        /// </summary>
        public const string UrlEnvironmentVariable = "ARMADA_MCP_URL";

        /// <summary>
        /// Default name of the scoped Armada server in generated configuration.
        /// </summary>
        public const string ServerName = "armada";

        /// <summary>
        /// Name used for the scoped server when the host configuration already has an entry called <see cref="ServerName"/>
        /// that cannot be replaced wholesale (Codex, OpenCode).
        /// </summary>
        public const string AlternateServerName = "armada_ask";

        #endregion

        #region Public-Methods

        /// <summary>
        /// True when conversation turns of this runtime connect to Armada's MCP server with a run token, so
        /// mutating Armada tool calls are held for approval.
        /// </summary>
        /// <param name="runtime">The captain's runtime.</param>
        /// <returns>True when Ask approval gating applies.</returns>
        public static bool SupportsApprovalGating(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                case AgentRuntimeEnum.Codex:
                case AgentRuntimeEnum.Gemini:
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.Mux:
                case AgentRuntimeEnum.OpenCode:
                case AgentRuntimeEnum.Pi:
                case AgentRuntimeEnum.ApiEndpoint:
                    return true;
                case AgentRuntimeEnum.Antigravity:
                    // agy has no per-invocation MCP override that leaves the login's profile in place (see CaptainLaunchIsolationPlanner).
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Add OpenCode's configuration to a plan: every MCP server of the host off, and Armada's on when the launch has a token.
        /// </summary>
        /// <param name="request">Plan inputs.</param>
        /// <param name="plan">Plan to add to.</param>
        /// <param name="url">Armada's MCP URL, or null when the launch has no token.</param>
        internal static void AddOpenCode(CaptainThreadMcpPlanRequest request, CaptainLaunchIsolationPlan plan, string? url)
        {
            List<string> hostNames = new List<string>();
            List<string> documents = new List<string>(request.HostOpenCodeConfigDocuments);
            if (!String.IsNullOrWhiteSpace(request.ExistingOpenCodeConfigContent)) documents.Add(request.ExistingOpenCodeConfigContent!);
            foreach (string document in documents)
            {
                foreach (string name in FindKeyedServerNames(document))
                {
                    if (!hostNames.Contains(name)) hostNames.Add(name);
                }
            }

            JsonObject root = ParseObjectOrEmpty(request.ExistingOpenCodeConfigContent);
            JsonObject mcp = root["mcp"] as JsonObject ?? new JsonObject();
            root["mcp"] = mcp;
            foreach (string name in hostNames)
            {
                JsonObject entry = mcp[name] as JsonObject ?? new JsonObject();
                entry["enabled"] = false;
                mcp[name] = entry;
            }

            if (url != null)
            {
                mcp[ChooseFreshName(hostNames)] = new JsonObject
                {
                    ["type"] = "remote",
                    ["url"] = url,
                    ["headers"] = new JsonObject { ["X-Token"] = "{env:" + TokenEnvironmentVariable + "}" },
                    ["enabled"] = true,
                };
            }

            ToolServerMcpConfig.AddOpenCode(request.ToolServers, request.ScopedConfigDirectory, plan, mcp);
            if (mcp.Count > 0) plan.EnvironmentOverrides["OPENCODE_CONFIG_CONTENT"] = root.ToJsonString();
        }

        /// <summary>
        /// Add pi's project file to a plan. pi has no per-launch MCP flag: it reads its user file and, for a trusted project,
        /// <c>.pi/mcp.json</c>, where a project entry replaces a user entry of the same name. Without a token the file is
        /// written only when the host has an Armada entry to replace, and what replaces it carries an empty token.
        /// </summary>
        /// <param name="request">Plan inputs.</param>
        /// <param name="plan">Plan to add to.</param>
        /// <param name="url">Armada's MCP URL.</param>
        /// <param name="hasToken">Whether the launch has a token.</param>
        internal static void AddPi(CaptainThreadMcpPlanRequest request, CaptainLaunchIsolationPlan plan, string url, bool hasToken)
        {
            if (String.IsNullOrWhiteSpace(request.WorkingDirectory)) return;
            List<string> names = new List<string>();
            if (hasToken) names.Add(ServerName);
            foreach (string document in request.HostPiMcpConfigDocuments)
            {
                foreach (string alias in FindKeyedArmadaServerNames(document, request.McpPort, request.McpHost))
                {
                    if (!names.Contains(alias)) names.Add(alias);
                }
            }

            string? existing = PiProjectMcpConfig.IsGenerated(request.ExistingPiProjectMcpJson) ? null : request.ExistingPiProjectMcpJson;
            foreach (string alias in FindKeyedArmadaServerNames(existing, request.McpPort, request.McpHost))
            {
                if (!names.Contains(alias)) names.Add(alias);
            }

            if (names.Count == 0 && request.ToolServers.Count == 0) return;
            JsonObject root = ParseObjectOrEmpty(existing);
            JsonObject servers = root["mcpServers"] as JsonObject ?? new JsonObject();
            root["mcpServers"] = servers;
            foreach (string name in names)
            {
                servers[name] = new JsonObject
                {
                    ["type"] = "http",
                    ["url"] = url,
                    ["headers"] = new JsonObject { ["X-Token"] = "${" + TokenEnvironmentVariable + "}" },
                    ["exposure"] = PiProjectMcpConfig.Exposure,
                    ["description"] = PiProjectMcpConfig.GeneratedDescription,
                };
            }

            ToolServerMcpConfig.AddKeyed(request.ToolServers, request.ScopedConfigDirectory, plan, servers);

            plan.FilesToWrite.Add(new IsolationConfigFile(PiProjectMcpConfig.RelativePath, root.ToJsonString(_Indented))
            {
                RelativeToWorkingDirectory = true,
                ExcludeFromGit = true,
                RemoveAfterExit = true,
                OriginalContents = existing
            });
            plan.ExtraArguments.Add("--approve");
            // Armada's pi permission gate extension (Approve in Armada) calls cli_permission_prompt at this URL.
            if (hasToken) plan.EnvironmentOverrides[UrlEnvironmentVariable] = url;
        }

        /// <summary>
        /// Find the names of the MCP servers in a Codex <c>config.toml</c> that point at Armada: any server whose name
        /// contains "armada", whose URL targets the Admiral MCP port, or whose command runs the Armada CLI or Helm.
        /// Handles <c>[mcp_servers.name]</c> tables (including sub-tables such as <c>.env</c>) and inline entries under a
        /// <c>[mcp_servers]</c> table. Unparseable input yields an empty list.
        /// </summary>
        /// <param name="toml">The configuration text, or null.</param>
        /// <param name="mcpPort">The Admiral MCP port.</param>
        /// <returns>Distinct server names in file order.</returns>
        public static List<string> FindCodexArmadaServerNames(string? toml, int mcpPort)
        {
            return FindCodexArmadaServerNames(toml, mcpPort, ArmadaMcpConfigBuilder.DefaultHost);
        }

        /// <summary>
        /// Find the names of the MCP servers in a Codex <c>config.toml</c> that point at Armada, recognizing URLs on the
        /// MCP port at any loopback host (localhost, 127.0.0.1, ::1) or at the configured client host as the same server.
        /// </summary>
        /// <param name="toml">The configuration text, or null.</param>
        /// <param name="mcpPort">The Admiral MCP port.</param>
        /// <param name="mcpHost">The configured client host (see <see cref="ArmadaMcpConfigBuilder.ClientHostFor"/>).</param>
        /// <returns>Distinct server names in file order.</returns>
        public static List<string> FindCodexArmadaServerNames(string? toml, int mcpPort, string mcpHost)
        {
            List<string> names = new List<string>();
            if (String.IsNullOrWhiteSpace(toml)) return names;

            Dictionary<string, string> bodies = new Dictionary<string, string>(StringComparer.Ordinal);
            List<string> order = new List<string>();
            ParseCodexServers(toml!, bodies, order);

            foreach (string name in order)
            {
                if (IsArmadaServer(name, bodies[name], mcpPort, mcpHost)) names.Add(name);
            }

            return names;
        }

        /// <summary>
        /// Every MCP server name in a Codex <c>config.toml</c> (<c>[mcp_servers.name]</c> tables and inline entries under a
        /// <c>[mcp_servers]</c> table), in file order. Used by full launch isolation to disable every host server through
        /// <c>-c</c> overrides without moving <c>CODEX_HOME</c>. Unparseable input yields an empty list.
        /// </summary>
        /// <param name="toml">The configuration text, or null.</param>
        /// <returns>Distinct server names in file order.</returns>
        public static List<string> FindCodexServerNames(string? toml)
        {
            List<string> order = new List<string>();
            if (String.IsNullOrWhiteSpace(toml)) return order;
            ParseCodexServers(toml!, new Dictionary<string, string>(StringComparer.Ordinal), order);
            return order;
        }

        /// <summary>
        /// Whether a Codex server name can be addressed by a bare dotted <c>-c</c> key (letters, digits, '_' and '-').
        /// </summary>
        /// <param name="name">The server name.</param>
        /// <returns>True for a bare key.</returns>
        public static bool IsBareTomlKey(string? name)
        {
            return !String.IsNullOrEmpty(name) && _TomlBareKey.IsMatch(name);
        }

        /// <summary>
        /// A server name not in a list: <see cref="ServerName"/> when free, otherwise <see cref="AlternateServerName"/> with a
        /// numeric suffix when needed.
        /// </summary>
        /// <param name="taken">Names already used.</param>
        /// <returns>The fresh name.</returns>
        public static string FreshServerName(List<string> taken)
        {
            return ChooseFreshName(taken ?? new List<string>());
        }

        private static void ParseCodexServers(string toml, Dictionary<string, string> bodies, List<string> order)
        {
            string? current = null;
            bool inServersTable = false;

            string[] lines = toml.Replace("\r\n", "\n").Split('\n');
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;

                if (line.StartsWith("[", StringComparison.Ordinal))
                {
                    current = null;
                    inServersTable = false;
                    Match serverHeader = _CodexServerHeader.Match(line);
                    if (serverHeader.Success)
                    {
                        current = serverHeader.Groups["quoted"].Success ? serverHeader.Groups["quoted"].Value : serverHeader.Groups["bare"].Value;
                        AddBody(bodies, order, current, String.Empty);
                    }
                    else if (_CodexServersTable.IsMatch(line))
                    {
                        inServersTable = true;
                    }

                    continue;
                }

                if (current != null)
                {
                    AddBody(bodies, order, current, line);
                }
                else if (inServersTable)
                {
                    Match inline = _CodexInlineServer.Match(line);
                    if (inline.Success)
                    {
                        string name = inline.Groups["quoted"].Success ? inline.Groups["quoted"].Value : inline.Groups["bare"].Value;
                        AddBody(bodies, order, name, inline.Groups["rest"].Value);
                    }
                }
            }
        }

        /// <summary>
        /// Find the names of the MCP servers in a keyed JSON or JSONC client configuration (OpenCode <c>mcp</c>, or
        /// <c>mcpServers</c> for Cursor, Gemini, and Claude Code) that point at Armada, using the same rules as
        /// <see cref="FindCodexArmadaServerNames(string, int)"/>. Unparseable input yields an empty list.
        /// </summary>
        /// <param name="json">The configuration text, or null.</param>
        /// <param name="mcpPort">The Admiral MCP port.</param>
        /// <returns>Distinct server names.</returns>
        public static List<string> FindKeyedArmadaServerNames(string? json, int mcpPort)
        {
            return FindKeyedArmadaServerNames(json, mcpPort, ArmadaMcpConfigBuilder.DefaultHost);
        }

        /// <summary>
        /// Find the names of the MCP servers in a keyed JSON or JSONC client configuration that point at Armada,
        /// recognizing URLs on the MCP port at any loopback host or at the configured client host as the same server.
        /// </summary>
        /// <param name="json">The configuration text, or null.</param>
        /// <param name="mcpPort">The Admiral MCP port.</param>
        /// <param name="mcpHost">The configured client host (see <see cref="ArmadaMcpConfigBuilder.ClientHostFor"/>).</param>
        /// <returns>Distinct server names.</returns>
        public static List<string> FindKeyedArmadaServerNames(string? json, int mcpPort, string mcpHost)
        {
            List<string> names = new List<string>();
            foreach (Dictionary<string, object?> map in ReadKeyedServers(json))
            {
                foreach (KeyValuePair<string, object?> entry in map)
                {
                    string body = entry.Value?.ToString() ?? String.Empty;
                    if (IsArmadaServer(entry.Key, body, mcpPort, mcpHost) && !names.Contains(entry.Key)) names.Add(entry.Key);
                }
            }

            return names;
        }

        /// <summary>
        /// Every MCP server name in a keyed JSON or JSONC client configuration. Unparseable input yields an empty list.
        /// </summary>
        /// <param name="json">The configuration text, or null.</param>
        /// <returns>Distinct server names in file order.</returns>
        public static List<string> FindKeyedServerNames(string? json)
        {
            List<string> names = new List<string>();
            foreach (Dictionary<string, object?> map in ReadKeyedServers(json))
            {
                foreach (string name in map.Keys)
                {
                    if (!names.Contains(name)) names.Add(name);
                }
            }

            return names;
        }

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Indented = new JsonSerializerOptions { WriteIndented = true };

        private static readonly JsonSerializerOptions _Lenient = new JsonSerializerOptions
        {
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            PropertyNameCaseInsensitive = false,
        };

        private static readonly Regex _TomlBareKey = new Regex("^[A-Za-z0-9_-]+$", RegexOptions.Compiled);

        private static readonly Regex _CodexServerHeader = new Regex(
            "^\\[\\s*mcp_servers\\s*\\.\\s*(?:\"(?<quoted>[^\"]+)\"|(?<bare>[A-Za-z0-9_-]+))\\s*(?:\\..*)?\\]\\s*(?:#.*)?$",
            RegexOptions.Compiled);

        private static readonly Regex _CodexServersTable = new Regex("^\\[\\s*mcp_servers\\s*\\]\\s*(?:#.*)?$", RegexOptions.Compiled);

        private static readonly Regex _CodexInlineServer = new Regex(
            "^(?:\"(?<quoted>[^\"]+)\"|(?<bare>[A-Za-z0-9_-]+))\\s*=\\s*(?<rest>\\{.*)$",
            RegexOptions.Compiled);

        private static readonly Regex _HttpUrl = new Regex("https?://[^\\s\"'<>{},]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex _ArmadaCommand = new Regex(
            "(?:^|[\"'\\s/\\\\])armada(?:\\.exe|\\.cmd)?[\"']",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        #endregion

        #region Private-Methods

        private static List<Dictionary<string, object?>> ReadKeyedServers(string? json)
        {
            List<Dictionary<string, object?>> maps = new List<Dictionary<string, object?>>();
            if (String.IsNullOrWhiteSpace(json)) return maps;
            HostMcpConfigDocument? document;
            try
            {
                document = JsonSerializer.Deserialize<HostMcpConfigDocument>(json!, _Lenient);
            }
            catch (JsonException)
            {
                return maps;
            }

            if (document?.Mcp != null) maps.Add(document.Mcp);
            if (document?.McpServers != null) maps.Add(document.McpServers);
            return maps;
        }

        private static void AddBody(Dictionary<string, string> bodies, List<string> order, string name, string text)
        {
            if (!bodies.ContainsKey(name))
            {
                bodies[name] = String.Empty;
                order.Add(name);
            }

            bodies[name] = bodies[name] + "\n" + text;
        }

        private static bool IsArmadaServer(string name, string body, int mcpPort, string mcpHost)
        {
            if (name.IndexOf("armada", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (String.IsNullOrEmpty(body)) return false;
            if (body.Contains(CredentialTokens.HarnessPrefix, StringComparison.Ordinal)) return true;
            if (mcpPort > 0)
            {
                foreach (Match urlMatch in _HttpUrl.Matches(body))
                {
                    string candidate = urlMatch.Value;
                    if (ArmadaMcpConfigBuilder.IsArmadaMcpUrl(candidate, mcpPort, mcpHost)) return true;
                    if (IsMcpPathOnPort(candidate, mcpPort)) return true;
                }
            }

            if (body.IndexOf("Armada.Helm", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return _ArmadaCommand.IsMatch(body);
        }

        private static bool IsMcpPathOnPort(string url, int mcpPort)
        {
            // Any host serving /mcp on the Admiral MCP port. The standard web ports say nothing about whose server it is.
            if (mcpPort == 80 || mcpPort == 443) return false;
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)) return false;
            if (uri.Port != mcpPort) return false;
            return String.Equals(uri.AbsolutePath.TrimEnd('/'), "/mcp", StringComparison.OrdinalIgnoreCase);
        }

        private static string ChooseFreshName(List<string> taken)
        {
            if (!taken.Contains(ServerName)) return ServerName;
            string candidate = AlternateServerName;
            int suffix = 2;
            while (taken.Contains(candidate))
            {
                candidate = AlternateServerName + "_" + suffix.ToString(CultureInfo.InvariantCulture);
                suffix++;
            }

            return candidate;
        }

        private static JsonObject ParseObjectOrEmpty(string? json)
        {
            if (String.IsNullOrWhiteSpace(json)) return new JsonObject();
            try
            {
                JsonNode? node = JsonNode.Parse(json!, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                return node as JsonObject ?? new JsonObject();
            }
            catch (JsonException)
            {
                return new JsonObject();
            }
        }

        #endregion
    }
}
