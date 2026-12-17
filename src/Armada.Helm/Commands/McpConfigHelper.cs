namespace Armada.Helm.Commands
{
    using System.Diagnostics;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core.Services;

    internal static class McpConfigHelper
    {
        internal sealed record ConfigTarget(
            string ClientName,
            string FilePath,
            JsonObject? ArmadaConfig = null,
            bool IsProjectScoped = false,
            bool InstallAgent = false,
            string? CliCommand = null,
            string[]? InstallArgs = null,
            string[]? RemoveArgs = null,
            string? RemoveBeforeInstallName = null,
            string? ManualInstallCommand = null,
            string? ManualRemoveCommand = null,
            bool IsMuxServers = false,
            bool IsOpenCodeConfig = false,
            McpClientKindEnum Kind = McpClientKindEnum.ClaudeCode,
            JsonObject? ManualConfig = null);

        /// <summary>
        /// Where the MCP client config files live: the user's home, the project directory (Cursor), and Mux's config
        /// directory. Tests pass temporary directories.
        /// </summary>
        internal sealed record McpInstallPaths(string HomeDirectory, string ProjectDirectory, string MuxConfigDirectory)
        {
            internal static McpInstallPaths Default()
            {
                return new McpInstallPaths(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    Environment.CurrentDirectory,
                    GetMuxConfigDirectory());
            }
        }

        /// <summary>
        /// Placeholder shown instead of the token in printed snippets.
        /// </summary>
        internal const string TokenPlaceholder = "<token>";

        internal sealed record ApplyResult(string ClientName, string FilePath, bool Changed, string Message, bool IsProjectScoped = false);
        internal sealed record InstructionTarget(string ClientName, string FilePath, string Content, bool IsProjectScoped = false);

        internal static JsonSerializerOptions JsonOptions { get; } = new JsonSerializerOptions { WriteIndented = true };

        /// <summary>
        /// Options for printed snippets: placeholders such as &lt;token&gt; stay readable instead of \u003C escapes.
        /// </summary>
        internal static JsonSerializerOptions PrintJsonOptions { get; } = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        private const string ManagedBlockStart = "<!-- armada:mcp:begin -->";
        private const string ManagedBlockEnd = "<!-- armada:mcp:end -->";
        private const string SourceMcpFramework = "net10.0";

        internal static string GetMcpUrl(int mcpPort, string host)
        {
            // Voltaic serves the modern MCP Streamable HTTP transport at /mcp (POST for JSON-RPC,
            // GET for the SSE notification stream, DELETE to terminate the session). This is the
            // endpoint modern MCP clients (Claude Code, Gemini, Cursor, Mux) expect. The legacy
            // /rpc + /events pair is still served for older clients but is no longer advertised.
            // The host must be the one the MCP listener is bound with (ArmadaMcpConfigBuilder.ClientHostFor of
            // rest.hostname): a listener bound to 127.0.0.1 answers http://localhost:<port>/mcp with HTTP 404.
            return ArmadaMcpConfigBuilder.GetMcpUrl(mcpPort, host);
        }

        internal static string GetClaudeJsonPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude.json");
        }

        internal static string GetClaudeAgentPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "agents", "armada.md");
        }

        internal static string GetCodexConfigPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex", "config.toml");
        }

        internal static string GetProjectAgentsPath()
        {
            return Path.Combine(Environment.CurrentDirectory, "AGENTS.md");
        }

        internal static string GetProjectGeminiInstructionsPath()
        {
            return Path.Combine(Environment.CurrentDirectory, "GEMINI.md");
        }

        internal static string GetGeminiConfigPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini", "settings.json");
        }

        internal static string GetCursorConfigPath()
        {
            return Path.Combine(Environment.CurrentDirectory, ".cursor", "mcp.json");
        }

        /// <summary>
        /// Resolve OpenCode's global config directory (~/.config/opencode) and its opencode.json file.
        /// </summary>
        internal static string GetOpenCodeConfigDirectory()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "opencode");
        }

        /// <summary>
        /// Path to OpenCode's global config file. Prefers an existing opencode.jsonc (which OpenCode reads)
        /// so we update the active file; otherwise targets opencode.json.
        /// </summary>
        internal static string GetOpenCodeConfigPath()
        {
            string dir = GetOpenCodeConfigDirectory();
            string jsonc = Path.Combine(dir, "opencode.jsonc");
            if (File.Exists(jsonc)) return jsonc;
            return Path.Combine(dir, "opencode.json");
        }

        /// <summary>
        /// Whether OpenCode appears to be installed, so `armada mcp install` can configure it. True when
        /// OpenCode's config directory exists or an `opencode` executable is resolvable on PATH.
        /// </summary>
        internal static bool IsOpenCodeAvailable()
        {
            try
            {
                if (Directory.Exists(GetOpenCodeConfigDirectory()))
                    return true;
            }
            catch
            {
            }

            return ResolveExecutableOnPath(OperatingSystem.IsWindows()
                ? new[] { "opencode.exe", "opencode.cmd", "opencode" }
                : new[] { "opencode" }) != null;
        }

        private static string? ResolveExecutableOnPath(string[] names)
        {
            string? pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (String.IsNullOrEmpty(pathEnv)) return null;

            foreach (string dir in pathEnv.Split(Path.PathSeparator))
            {
                if (String.IsNullOrWhiteSpace(dir)) continue;
                foreach (string name in names)
                {
                    try
                    {
                        string candidate = Path.Combine(dir.Trim(), name);
                        if (File.Exists(candidate)) return candidate;
                    }
                    catch
                    {
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Resolve Mux's config directory: the MUX_CONFIG_DIR environment variable if set, otherwise ~/.mux.
        /// </summary>
        internal static string GetMuxConfigDirectory()
        {
            string? envDir = Environment.GetEnvironmentVariable("MUX_CONFIG_DIR");
            if (!String.IsNullOrWhiteSpace(envDir))
                return Path.GetFullPath(Environment.ExpandEnvironmentVariables(envDir.Trim()));

            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".mux");
        }

        /// <summary>
        /// Path to Mux's MCP servers file (mcp-servers.json) inside the active Mux config directory.
        /// </summary>
        internal static string GetMuxMcpServersPath()
        {
            return Path.Combine(GetMuxConfigDirectory(), "mcp-servers.json");
        }

        /// <summary>
        /// Resolve a Mux executable on PATH, or null if none is found.
        /// </summary>
        internal static string? ResolveMuxExecutable()
        {
            string? pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (String.IsNullOrEmpty(pathEnv))
                return null;

            string[] names = OperatingSystem.IsWindows()
                ? new[] { "mux.exe", "mux.cmd", "mux.bat", "mux" }
                : new[] { "mux" };

            foreach (string dir in pathEnv.Split(Path.PathSeparator))
            {
                if (String.IsNullOrWhiteSpace(dir))
                    continue;

                foreach (string name in names)
                {
                    try
                    {
                        string candidate = Path.Combine(dir.Trim(), name);
                        if (File.Exists(candidate))
                            return candidate;
                    }
                    catch
                    {
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Whether Mux appears to be installed on this machine, so `armada mcp install` can configure it.
        /// True when Mux's config directory already exists (created on Mux's first run) or a Mux
        /// executable is resolvable on PATH.
        /// </summary>
        internal static bool IsMuxAvailable()
        {
            try
            {
                if (Directory.Exists(GetMuxConfigDirectory()))
                    return true;
            }
            catch
            {
            }

            return ResolveMuxExecutable() != null;
        }

        /// <summary>
        /// pi's user MCP configuration file: <c>$PI_CODING_AGENT_DIR/mcp.json</c> when that variable is set, otherwise
        /// <c>&lt;home&gt;/.pi/agent/mcp.json</c>.
        /// </summary>
        /// <param name="homeDirectory">Home directory; null for the user's profile.</param>
        /// <returns>The path.</returns>
        internal static string GetPiConfigPath(string? homeDirectory = null)
        {
            string? agentDirectory = Environment.GetEnvironmentVariable("PI_CODING_AGENT_DIR");
            if (!String.IsNullOrWhiteSpace(agentDirectory)) return Path.Combine(agentDirectory!, "mcp.json");
            string home = homeDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, ".pi", "agent", "mcp.json");
        }

        /// <summary>
        /// The Antigravity CLI (<c>agy</c>) resolved on PATH, or null when it is not installed.
        /// </summary>
        /// <returns>The resolved path, or null.</returns>
        internal static string? ResolveAntigravityCommand()
        {
            return ResolveExecutableOnPath(OperatingSystem.IsWindows()
                ? new[] { "agy.exe", "agy.cmd", "agy" }
                : new[] { "agy" });
        }

        /// <summary>
        /// Whether pi is installed, so `armada mcp install` can configure it: a <c>pi</c> executable resolves on PATH and
        /// identifies itself as pi in its <c>--help</c> output (other tools are also named <c>pi</c>).
        /// </summary>
        /// <returns>True when pi is available.</returns>
        internal static bool IsPiAvailable()
        {
            return IsPiExecutable(ResolveExecutableOnPath(OperatingSystem.IsWindows()
                ? new[] { "pi.cmd", "pi.exe", "pi" }
                : new[] { "pi" }));
        }

        /// <summary>
        /// Whether a resolved executable is the pi coding agent.
        /// </summary>
        /// <param name="path">Resolved executable path, or null.</param>
        /// <returns>True when the executable identifies itself as pi.</returns>
        internal static bool IsPiExecutable(string? path)
        {
            return !String.IsNullOrEmpty(path) && RuntimeDetectionService.IsPiCommand(path!);
        }

        internal static List<ConfigTarget> BuildTargets(int mcpPort, string host)
        {
            return BuildTargets(mcpPort, host, IsPiAvailable());
        }

        internal static List<ConfigTarget> BuildTargets(int mcpPort, string host, bool includePi)
        {
            string mcpUrl = GetMcpUrl(mcpPort, host);
            string codexCommand = ResolveCliCommand("codex");
            string geminiCommand = ResolveCliCommand("gemini");

            List<ConfigTarget> targets = new List<ConfigTarget>
            {
                new(
                    "Claude Code",
                    GetClaudeJsonPath(),
                    new JsonObject
                    {
                        ["type"] = "http",
                        ["url"] = mcpUrl,
                    },
                    InstallAgent: true,
                    ManualInstallCommand: BuildClaudeCliCommand(mcpPort, host),
                    Kind: McpClientKindEnum.ClaudeCode),
                new(
                    "Codex",
                    GetCodexConfigPath(),
                    CliCommand: codexCommand,
                    InstallArgs: BuildCodexInstallArgs(),
                    RemoveArgs: new[] { "mcp", "remove", "armada" },
                    RemoveBeforeInstallName: "armada",
                    ManualInstallCommand: BuildCodexManualInstallCommand(codexCommand),
                    ManualRemoveCommand: codexCommand + " mcp remove armada",
                    Kind: McpClientKindEnum.Codex),
                new(
                    "Gemini CLI",
                    GetGeminiConfigPath(),
                    CliCommand: geminiCommand,
                    InstallArgs: new[] { "mcp", "add", "--scope", "user", "--transport", "http", "armada", mcpUrl },
                    RemoveArgs: new[] { "mcp", "remove", "armada" },
                    ManualInstallCommand: geminiCommand + " mcp add --scope user --transport http armada " + mcpUrl,
                    ManualRemoveCommand: geminiCommand + " mcp remove armada",
                    Kind: McpClientKindEnum.GeminiCli),
                new(
                    "Cursor",
                    GetCursorConfigPath(),
                    new JsonObject
                    {
                        ["url"] = mcpUrl,
                        ["transport"] = "http",
                    },
                    IsProjectScoped: true,
                    Kind: McpClientKindEnum.Cursor),
            };

            // Mux stores MCP servers as an array in mcp-servers.json (a different shape from the other
            // clients). Only offer it when Mux is actually present so `armada mcp install` does not
            // create a stray ~/.mux directory on machines without Mux.
            if (IsMuxAvailable())
            {
                targets.Add(new(
                    "Mux",
                    GetMuxMcpServersPath(),
                    new JsonObject
                    {
                        ["name"] = "armada",
                        ["transport"] = "http",
                        ["url"] = ArmadaMcpConfigBuilder.GetMcpBaseUrl(mcpPort, host),
                        ["mcpPath"] = "/mcp",
                    },
                    IsMuxServers: true,
                    Kind: McpClientKindEnum.Mux));
            }

            // OpenCode reads MCP servers under an "mcp" object (not "mcpServers") in opencode.json, using a
            // "remote" type for HTTP servers. Only offer it when OpenCode is present so we do not create a
            // stray config directory on machines without OpenCode.
            if (IsOpenCodeAvailable())
            {
                targets.Add(new(
                    "OpenCode",
                    GetOpenCodeConfigPath(),
                    new JsonObject
                    {
                        ["type"] = "remote",
                        ["url"] = mcpUrl,
                        ["enabled"] = true,
                    },
                    IsOpenCodeConfig: true,
                    Kind: McpClientKindEnum.OpenCode));
            }

            // pi keeps user MCP servers under "mcpServers" in ~/.pi/agent/mcp.json (or $PI_CODING_AGENT_DIR/mcp.json);
            // existing entries are kept. Only offered when a pi executable is found, so no stray ~/.pi is created.
            if (includePi)
            {
                targets.Add(new(
                    "pi",
                    GetPiConfigPath(),
                    new JsonObject
                    {
                        ["type"] = "http",
                        ["url"] = mcpUrl,
                    },
                    Kind: McpClientKindEnum.Pi));
            }

            // Antigravity keeps MCP servers in ~/.gemini/config/mcp_config.json, written by its own 'agy mcp add'. Only
            // offered when agy resolves on PATH.
            string? agyCommand = ResolveAntigravityCommand();
            if (agyCommand != null)
            {
                targets.Add(new(
                    "Antigravity",
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini", "config", "mcp_config.json"),
                    CliCommand: agyCommand,
                    InstallArgs: new[] { "mcp", "add", "--type", "http", "armada", mcpUrl },
                    RemoveArgs: new[] { "mcp", "remove", "armada" },
                    ManualInstallCommand: "agy mcp add --type http armada " + mcpUrl,
                    ManualRemoveCommand: "agy mcp remove armada",
                    Kind: McpClientKindEnum.Antigravity));
            }

            return targets;
        }

        /// <summary>
        /// Client configurations for a remote Admiral's HTTP MCP endpoint with a bearer token. Claude Code, Gemini CLI,
        /// Cursor, OpenCode, and pi get an <c>Authorization: Bearer</c> header in their config file; Mux gets an
        /// <c>auth</c> block sending the same header; Codex reads the token from <c>ARMADA_TOKEN</c> at runtime
        /// (<c>codex mcp add --bearer-token-env-var</c>), so it is not written to disk. Printed snippets use
        /// <see cref="TokenPlaceholder"/>.
        /// </summary>
        /// <param name="mcpUrl">Full MCP URL, for example <c>https://armada.example.com:7891/mcp</c>.</param>
        /// <param name="bearerToken">Bearer token.</param>
        /// <param name="paths">Config locations.</param>
        /// <param name="includeMux">Include Mux.</param>
        /// <param name="includeOpenCode">Include OpenCode.</param>
        /// <param name="includePi">Include pi.</param>
        /// <returns>Targets.</returns>
        internal static List<ConfigTarget> BuildRemoteTargets(string mcpUrl, string bearerToken, McpInstallPaths paths, bool includeMux, bool includeOpenCode, bool includePi = false)
        {
            if (String.IsNullOrWhiteSpace(mcpUrl)) throw new ArgumentNullException(nameof(mcpUrl));
            if (String.IsNullOrWhiteSpace(bearerToken)) throw new ArgumentNullException(nameof(bearerToken));
            if (paths == null) throw new ArgumentNullException(nameof(paths));

            string codexCommand = ResolveCliCommand("codex");
            Uri uri = new Uri(mcpUrl, UriKind.Absolute);
            string muxBase = uri.GetLeftPart(UriPartial.Authority);
            string muxPath = String.IsNullOrEmpty(uri.AbsolutePath) || uri.AbsolutePath == "/" ? "/mcp" : uri.AbsolutePath;

            List<ConfigTarget> targets = new List<ConfigTarget>
            {
                new(
                    "Claude Code",
                    Path.Combine(paths.HomeDirectory, ".claude.json"),
                    new JsonObject { ["type"] = "http", ["url"] = mcpUrl, ["headers"] = BearerHeaders(bearerToken) },
                    InstallAgent: true,
                    ManualInstallCommand: "claude mcp add --transport http --scope user armada " + mcpUrl + " --header \"Authorization: Bearer " + TokenPlaceholder + "\"",
                    Kind: McpClientKindEnum.ClaudeCode),
                new(
                    "Codex",
                    Path.Combine(paths.HomeDirectory, ".codex", "config.toml"),
                    CliCommand: codexCommand,
                    InstallArgs: new[] { "mcp", "add", "armada", "--url", mcpUrl, "--bearer-token-env-var", Infrastructure.AdmiralTargetResolver.TokenEnvironmentVariable },
                    RemoveArgs: new[] { "mcp", "remove", "armada" },
                    RemoveBeforeInstallName: "armada",
                    ManualInstallCommand: codexCommand + " mcp add armada --url " + mcpUrl + " --bearer-token-env-var " + Infrastructure.AdmiralTargetResolver.TokenEnvironmentVariable,
                    ManualRemoveCommand: codexCommand + " mcp remove armada",
                    Kind: McpClientKindEnum.Codex),
                new(
                    "Gemini CLI",
                    Path.Combine(paths.HomeDirectory, ".gemini", "settings.json"),
                    new JsonObject { ["httpUrl"] = mcpUrl, ["headers"] = BearerHeaders(bearerToken) },
                    Kind: McpClientKindEnum.GeminiCli,
                    ManualConfig: new JsonObject { ["httpUrl"] = mcpUrl, ["headers"] = BearerHeaders(TokenPlaceholder) }),
                new(
                    "Cursor",
                    Path.Combine(paths.ProjectDirectory, ".cursor", "mcp.json"),
                    new JsonObject { ["url"] = mcpUrl, ["headers"] = BearerHeaders(bearerToken) },
                    IsProjectScoped: true,
                    Kind: McpClientKindEnum.Cursor,
                    ManualConfig: new JsonObject { ["url"] = mcpUrl, ["headers"] = BearerHeaders(TokenPlaceholder) }),
            };

            if (includeMux)
            {
                targets.Add(new(
                    "Mux",
                    Path.Combine(paths.MuxConfigDirectory, "mcp-servers.json"),
                    MuxEntry(muxBase, muxPath, bearerToken),
                    IsMuxServers: true,
                    Kind: McpClientKindEnum.Mux,
                    ManualConfig: MuxEntry(muxBase, muxPath, TokenPlaceholder)));
            }

            if (includeOpenCode)
            {
                string openCodeDir = Path.Combine(paths.HomeDirectory, ".config", "opencode");
                string jsonc = Path.Combine(openCodeDir, "opencode.jsonc");
                targets.Add(new(
                    "OpenCode",
                    File.Exists(jsonc) ? jsonc : Path.Combine(openCodeDir, "opencode.json"),
                    new JsonObject { ["type"] = "remote", ["url"] = mcpUrl, ["enabled"] = true, ["headers"] = BearerHeaders(bearerToken) },
                    IsOpenCodeConfig: true,
                    Kind: McpClientKindEnum.OpenCode,
                    ManualConfig: new JsonObject { ["type"] = "remote", ["url"] = mcpUrl, ["enabled"] = true, ["headers"] = BearerHeaders(TokenPlaceholder) }));
            }

            if (includePi)
            {
                targets.Add(new(
                    "pi",
                    GetPiConfigPath(paths.HomeDirectory),
                    new JsonObject { ["type"] = "http", ["url"] = mcpUrl, ["headers"] = BearerHeaders(bearerToken) },
                    Kind: McpClientKindEnum.Pi,
                    ManualConfig: new JsonObject { ["type"] = "http", ["url"] = mcpUrl, ["headers"] = BearerHeaders(TokenPlaceholder) }));
            }

            return targets;
        }

        /// <summary>
        /// Restrict a config file that now holds a bearer token to its owner (0600) on Unix. No-op on Windows, where the
        /// file inherits the profile directory's ACL.
        /// </summary>
        /// <param name="path">File path.</param>
        internal static void RestrictToOwner(string path)
        {
            if (OperatingSystem.IsWindows() || !File.Exists(path)) return;
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        private static JsonObject BearerHeaders(string token)
        {
            return new JsonObject { ["Authorization"] = "Bearer " + token };
        }

        private static JsonObject MuxEntry(string baseUrl, string mcpPath, string token)
        {
            return new JsonObject
            {
                ["name"] = "armada",
                ["transport"] = "http",
                ["url"] = baseUrl,
                ["mcpPath"] = mcpPath,
                ["auth"] = new JsonObject
                {
                    ["type"] = "apikey",
                    ["apiKeyHeader"] = "Authorization",
                    ["apiKeyValue"] = "Bearer " + token,
                },
            };
        }

        internal static List<InstructionTarget> BuildInstructionTargets()
        {
            return new List<InstructionTarget>
            {
                new(
                    "Codex/Cursor Rules",
                    GetProjectAgentsPath(),
                    GenerateAgentsInstructions(),
                    IsProjectScoped: true),
                new(
                    "Gemini CLI Instructions",
                    GetProjectGeminiInstructionsPath(),
                    GenerateGeminiInstructions(),
                    IsProjectScoped: true),
            };
        }

        internal static async Task<ApplyResult> InstallTargetAsync(ConfigTarget target)
        {
            if (target.IsMuxServers)
                return await InstallMuxServerAsync(target).ConfigureAwait(false);

            if (target.IsOpenCodeConfig)
                return await InstallOpenCodeServerAsync(target).ConfigureAwait(false);

            if (!String.IsNullOrEmpty(target.CliCommand) && target.InstallArgs != null)
            {
                if (!String.IsNullOrEmpty(target.RemoveBeforeInstallName))
                    await RunCliCommandAsync(target.CliCommand, new[] { "mcp", "remove", target.RemoveBeforeInstallName }).ConfigureAwait(false);

                bool success = await RunCliCommandAsync(target.CliCommand, target.InstallArgs).ConfigureAwait(false);
                return new ApplyResult(
                    target.ClientName,
                    target.FilePath,
                    success,
                    success
                        ? "Configured Armada MCP entry via native CLI."
                        : "Failed to configure Armada MCP entry via native CLI.",
                    target.IsProjectScoped);
            }

            if (target.ArmadaConfig == null)
                throw new InvalidOperationException("Config target does not define ArmadaConfig for file-based installation.");

            McpConfigDocument document = await ReadConfigAsync(target.FilePath).ConfigureAwait(false);
            JsonObject root = document.Root;
            if (root["mcpServers"] is not JsonObject)
            {
                root["mcpServers"] = new JsonObject();
            }

            JsonObject mcpServers = root["mcpServers"]!.AsObject();
            JsonNode? existing = mcpServers["armada"];
            bool changed = existing == null || !JsonNode.DeepEquals(existing, target.ArmadaConfig);
            mcpServers["armada"] = target.ArmadaConfig.DeepClone();

            string? backupPath = await WriteInstalledConfigAsync(target.FilePath, document, changed).ConfigureAwait(false);

            return new ApplyResult(
                target.ClientName,
                target.FilePath,
                changed,
                WithBackupNote(changed ? "Configured Armada MCP entry." : "Armada MCP entry already matched the expected configuration.", backupPath),
                target.IsProjectScoped);
        }

        internal static async Task<ApplyResult> RemoveTargetAsync(ConfigTarget target)
        {
            if (target.IsMuxServers)
                return await RemoveMuxServerAsync(target).ConfigureAwait(false);

            if (target.IsOpenCodeConfig)
                return await RemoveOpenCodeServerAsync(target).ConfigureAwait(false);

            if (!String.IsNullOrEmpty(target.CliCommand) && target.RemoveArgs != null)
            {
                bool success = await RunCliCommandAsync(target.CliCommand, target.RemoveArgs).ConfigureAwait(false);
                return new ApplyResult(
                    target.ClientName,
                    target.FilePath,
                    success,
                    success
                        ? "Removed Armada MCP entry via native CLI."
                        : "No Armada MCP entry was present or the native CLI is unavailable.",
                    target.IsProjectScoped);
            }

            if (!File.Exists(target.FilePath))
            {
                return new ApplyResult(
                    target.ClientName,
                    target.FilePath,
                    false,
                    "Configuration file does not exist; nothing to remove.",
                    target.IsProjectScoped);
            }

            McpConfigDocument document = await ReadConfigAsync(target.FilePath).ConfigureAwait(false);
            JsonObject root = document.Root;
            JsonObject? mcpServers = root["mcpServers"] as JsonObject;
            if (mcpServers == null || !mcpServers.ContainsKey("armada"))
            {
                return new ApplyResult(
                    target.ClientName,
                    target.FilePath,
                    false,
                    "No Armada MCP entry was present.",
                    target.IsProjectScoped);
            }

            mcpServers.Remove("armada");
            if (mcpServers.Count == 0)
            {
                root.Remove("mcpServers");
            }

            string? backupPath = await WriteConfigAsync(target.FilePath, document).ConfigureAwait(false);

            return new ApplyResult(
                target.ClientName,
                target.FilePath,
                true,
                WithBackupNote("Removed Armada MCP entry.", backupPath),
                target.IsProjectScoped);
        }

        /// <summary>
        /// Install the Armada HTTP server into Mux's mcp-servers.json, which stores servers as a
        /// "servers" array of objects (each carrying its own "name"), unlike the keyed "mcpServers"
        /// object used by the other clients.
        /// </summary>
        private static async Task<ApplyResult> InstallMuxServerAsync(ConfigTarget target)
        {
            if (target.ArmadaConfig == null)
                throw new InvalidOperationException("Mux config target does not define ArmadaConfig.");

            McpConfigDocument document = await ReadConfigAsync(target.FilePath).ConfigureAwait(false);
            JsonObject root = document.Root;
            if (root["servers"] is not JsonArray)
                root["servers"] = new JsonArray();

            JsonArray servers = root["servers"]!.AsArray();
            int existingIndex = FindMuxServerIndex(servers, "armada");

            bool changed;
            if (existingIndex >= 0)
            {
                changed = !JsonNode.DeepEquals(servers[existingIndex], target.ArmadaConfig);
                servers[existingIndex] = target.ArmadaConfig.DeepClone();
            }
            else
            {
                servers.Add(target.ArmadaConfig.DeepClone());
                changed = true;
            }

            string? backupPath = await WriteInstalledConfigAsync(target.FilePath, document, changed).ConfigureAwait(false);

            return new ApplyResult(
                target.ClientName,
                target.FilePath,
                changed,
                WithBackupNote(changed ? "Configured Armada MCP server (HTTP)." : "Armada MCP server already matched the expected configuration.", backupPath),
                target.IsProjectScoped);
        }

        /// <summary>
        /// Remove the Armada server entry from Mux's mcp-servers.json "servers" array.
        /// </summary>
        private static async Task<ApplyResult> RemoveMuxServerAsync(ConfigTarget target)
        {
            if (!File.Exists(target.FilePath))
            {
                return new ApplyResult(
                    target.ClientName,
                    target.FilePath,
                    false,
                    "Configuration file does not exist; nothing to remove.",
                    target.IsProjectScoped);
            }

            McpConfigDocument document = await ReadConfigAsync(target.FilePath).ConfigureAwait(false);
            JsonObject root = document.Root;
            JsonArray? servers = root["servers"] as JsonArray;
            if (servers == null || servers.Count == 0)
            {
                return new ApplyResult(
                    target.ClientName,
                    target.FilePath,
                    false,
                    "No Armada MCP server was present.",
                    target.IsProjectScoped);
            }

            int removed = 0;
            for (int i = servers.Count - 1; i >= 0; i--)
            {
                if (String.Equals(GetMuxServerName(servers[i]), "armada", StringComparison.Ordinal))
                {
                    servers.RemoveAt(i);
                    removed++;
                }
            }

            if (removed == 0)
            {
                return new ApplyResult(
                    target.ClientName,
                    target.FilePath,
                    false,
                    "No Armada MCP server was present.",
                    target.IsProjectScoped);
            }

            string? backupPath = await WriteConfigAsync(target.FilePath, document).ConfigureAwait(false);

            return new ApplyResult(
                target.ClientName,
                target.FilePath,
                true,
                WithBackupNote("Removed Armada MCP server.", backupPath),
                target.IsProjectScoped);
        }

        private static async Task<ApplyResult> InstallOpenCodeServerAsync(ConfigTarget target)
        {
            if (target.ArmadaConfig == null)
                throw new InvalidOperationException("OpenCode config target does not define ArmadaConfig.");

            McpConfigDocument document = await ReadConfigAsync(target.FilePath).ConfigureAwait(false);
            JsonObject root = document.Root;
            if (root["mcp"] is not JsonObject)
                root["mcp"] = new JsonObject();

            JsonObject mcp = root["mcp"]!.AsObject();
            JsonNode? existing = mcp["armada"];
            bool changed = existing == null || !JsonNode.DeepEquals(existing, target.ArmadaConfig);
            mcp["armada"] = target.ArmadaConfig.DeepClone();

            string? backupPath = await WriteInstalledConfigAsync(target.FilePath, document, changed).ConfigureAwait(false);

            return new ApplyResult(
                target.ClientName,
                target.FilePath,
                changed,
                WithBackupNote(changed ? "Configured Armada MCP entry." : "Armada MCP entry already matched the expected configuration.", backupPath),
                target.IsProjectScoped);
        }

        private static async Task<ApplyResult> RemoveOpenCodeServerAsync(ConfigTarget target)
        {
            if (!File.Exists(target.FilePath))
            {
                return new ApplyResult(
                    target.ClientName,
                    target.FilePath,
                    false,
                    "Configuration file does not exist; nothing to remove.",
                    target.IsProjectScoped);
            }

            McpConfigDocument document = await ReadConfigAsync(target.FilePath).ConfigureAwait(false);
            JsonObject root = document.Root;
            JsonObject? mcp = root["mcp"] as JsonObject;
            if (mcp == null || !mcp.ContainsKey("armada"))
            {
                return new ApplyResult(
                    target.ClientName,
                    target.FilePath,
                    false,
                    "No Armada MCP entry was present.",
                    target.IsProjectScoped);
            }

            mcp.Remove("armada");
            string? backupPath = await WriteConfigAsync(target.FilePath, document).ConfigureAwait(false);

            return new ApplyResult(
                target.ClientName,
                target.FilePath,
                true,
                WithBackupNote("Removed Armada MCP entry.", backupPath),
                target.IsProjectScoped);
        }

        private static int FindMuxServerIndex(JsonArray servers, string name)
        {
            for (int i = 0; i < servers.Count; i++)
            {
                if (String.Equals(GetMuxServerName(servers[i]), name, StringComparison.Ordinal))
                    return i;
            }

            return -1;
        }

        private static string? GetMuxServerName(JsonNode? node)
        {
            if (node is not JsonObject obj)
                return null;

            try
            {
                return obj["name"]?.GetValue<string>();
            }
            catch
            {
                return null;
            }
        }

        internal static async Task<ApplyResult> InstallClaudeAgentAsync()
        {
            string agentPath = GetClaudeAgentPath();
            Directory.CreateDirectory(Path.GetDirectoryName(agentPath)!);
            string content = GenerateAgentDefinition();
            bool changed = !File.Exists(agentPath) || !string.Equals(await File.ReadAllTextAsync(agentPath).ConfigureAwait(false), content, StringComparison.Ordinal);
            await File.WriteAllTextAsync(agentPath, content).ConfigureAwait(false);
            return new ApplyResult("Claude Code Agent", agentPath, changed, changed ? "Installed/updated armada agent definition." : "Armada agent definition already up to date.");
        }

        internal static async Task<ApplyResult> InstallInstructionTargetAsync(InstructionTarget target)
        {
            string managedContent = WrapManagedBlock(target.Content);
            string filePath = target.FilePath;
            string? existing = File.Exists(filePath) ? await File.ReadAllTextAsync(filePath).ConfigureAwait(false) : null;
            string updated = ManagedBlockEditor.Upsert(existing, managedContent, ManagedBlockStart, ManagedBlockEnd);
            bool changed = !String.Equals(existing ?? String.Empty, updated, StringComparison.Ordinal);

            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            await File.WriteAllTextAsync(filePath, updated).ConfigureAwait(false);

            return new ApplyResult(
                target.ClientName,
                filePath,
                changed,
                changed
                    ? "Installed/updated Armada orchestration instructions."
                    : "Armada orchestration instructions already up to date.",
                target.IsProjectScoped);
        }

        internal static Task<ApplyResult> RemoveClaudeAgentAsync()
        {
            string agentPath = GetClaudeAgentPath();
            if (!File.Exists(agentPath))
            {
                return Task.FromResult(new ApplyResult("Claude Code Agent", agentPath, false, "Agent file does not exist; nothing to remove."));
            }

            File.Delete(agentPath);
            return Task.FromResult(new ApplyResult("Claude Code Agent", agentPath, true, "Removed armada agent definition."));
        }

        internal static async Task<ApplyResult> RemoveInstructionTargetAsync(InstructionTarget target)
        {
            string filePath = target.FilePath;
            if (!File.Exists(filePath))
            {
                return new ApplyResult(target.ClientName, filePath, false, "Instruction file does not exist; nothing to remove.", target.IsProjectScoped);
            }

            string existing = await File.ReadAllTextAsync(filePath).ConfigureAwait(false);
            string updated = ManagedBlockEditor.Remove(existing, ManagedBlockStart, ManagedBlockEnd);
            if (String.Equals(existing, updated, StringComparison.Ordinal))
            {
                return new ApplyResult(target.ClientName, filePath, false, "No Armada-managed instructions were present.", target.IsProjectScoped);
            }

            if (String.IsNullOrWhiteSpace(updated))
            {
                File.Delete(filePath);
                return new ApplyResult(target.ClientName, filePath, true, "Removed Armada-managed instructions and deleted the empty file.", target.IsProjectScoped);
            }

            await File.WriteAllTextAsync(filePath, updated).ConfigureAwait(false);
            return new ApplyResult(target.ClientName, filePath, true, "Removed Armada-managed instructions.", target.IsProjectScoped);
        }

        internal static string BuildManualSnippet(ConfigTarget target)
        {
            if (!String.IsNullOrEmpty(target.ManualInstallCommand))
                return target.ManualInstallCommand;

            // ManualConfig is the printable form (token replaced by a placeholder) for configs that carry a credential.
            JsonObject? config = target.ManualConfig ?? target.ArmadaConfig;
            if (config == null)
                return "";

            if (target.IsMuxServers)
            {
                JsonObject muxRoot = new JsonObject
                {
                    ["servers"] = new JsonArray(config.DeepClone()),
                };
                return muxRoot.ToJsonString(PrintJsonOptions);
            }

            JsonObject root = new JsonObject
            {
                [target.IsOpenCodeConfig ? "mcp" : "mcpServers"] = new JsonObject
                {
                    ["armada"] = config.DeepClone(),
                },
            };
            return root.ToJsonString(PrintJsonOptions);
        }

        internal static string BuildManualRemoveSnippet(ConfigTarget target)
        {
            if (!String.IsNullOrEmpty(target.ManualRemoveCommand))
                return target.ManualRemoveCommand;

            if (target.IsMuxServers)
                return "Remove the object with \"name\": \"armada\" from the \"servers\" array in mcp-servers.json (or run /mcp in Mux and remove the armada server).";

            return "Remove the `armada` object from the `mcpServers` section.";
        }

        internal static string BuildClaudeCliCommand(int mcpPort, string host)
        {
            return $"claude mcp add --transport http --scope user armada {GetMcpUrl(mcpPort, host)}";
        }

        internal static string BuildClaudeStdioCommand()
        {
            return "claude mcp add --scope user armada -- armada mcp stdio";
        }

        internal static string BuildCodexManualInstallCommand(string codexCommand)
        {
            return String.Join(" ", BuildCliCommandParts(codexCommand, BuildCodexInstallArgs()));
        }

        private static string[] BuildCodexInstallArgs()
        {
            List<string> args = new List<string> { "mcp", "add", "armada", "--" };
            args.AddRange(BuildCodexStdioCommandParts());
            return args.ToArray();
        }

        private static IEnumerable<string> BuildCodexStdioCommandParts()
        {
            if (TryGetSourceHelmAssemblyPath(out string? helmAssemblyPath))
            {
                return new[]
                {
                    "dotnet",
                    helmAssemblyPath!,
                    "mcp",
                    "stdio"
                };
            }

            return new[] { "armada", "mcp", "stdio" };
        }

        private static bool TryGetSourceHelmAssemblyPath(out string? helmAssemblyPath)
        {
            helmAssemblyPath = null;

            try
            {
                string assemblyDir = AppContext.BaseDirectory;
                string candidate = Path.Combine(assemblyDir, "Armada.Helm.dll");
                if (!File.Exists(candidate))
                    return false;

                if (TryGetSourceHelmProjectPath(out _))
                {
                    helmAssemblyPath = candidate;
                    return true;
                }
            }
            catch
            {
            }

            return false;
        }

        private static bool TryGetSourceHelmProjectPath(out string? helmProjectPath)
        {
            helmProjectPath = null;

            try
            {
                string assemblyDir = AppContext.BaseDirectory;
                DirectoryInfo? current = new DirectoryInfo(assemblyDir);
                while (current != null)
                {
                    string candidate = Path.Combine(current.FullName, "src", "Armada.Helm", "Armada.Helm.csproj");
                    if (File.Exists(candidate))
                    {
                        helmProjectPath = candidate;
                        return true;
                    }
                    current = current.Parent;
                }
            }
            catch
            {
            }

            return false;
        }

        private static IEnumerable<string> BuildCliCommandParts(string command, IEnumerable<string> args)
        {
            yield return QuoteIfNeeded(command);
            foreach (string arg in args)
                yield return QuoteIfNeeded(arg);
        }

        private static string QuoteIfNeeded(string value)
        {
            if (String.IsNullOrEmpty(value)) return "\"\"";
            return value.Any(Char.IsWhiteSpace) ? $"\"{value}\"" : value;
        }

        private static string WrapManagedBlock(string content)
        {
            return $"{ManagedBlockStart}{Environment.NewLine}{content.Trim()}{Environment.NewLine}{ManagedBlockEnd}";
        }

        /// <summary>
        /// Read an MCP client config file. A missing or empty file reads as an empty object. JSONC (comments and
        /// trailing commas) is accepted, and the document records that it used that syntax so a rewrite can back the
        /// original up first.
        /// </summary>
        /// <param name="path">Config file path.</param>
        /// <returns>The parsed document.</returns>
        /// <exception cref="InvalidDataException">The file's root is not a JSON object, so Armada will not rewrite it.</exception>
        internal static async Task<McpConfigDocument> ReadConfigAsync(string path)
        {
            if (!File.Exists(path))
            {
                return new McpConfigDocument(new JsonObject(), false);
            }

            string text = await File.ReadAllTextAsync(path).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(text))
            {
                return new McpConfigDocument(new JsonObject(), false);
            }

            // A strict parse that succeeds means plain JSON. Otherwise accept JSONC so files like opencode.jsonc parse,
            // and remember that a rewrite would drop the comments and trailing commas.
            bool hasJsoncSyntax = false;
            JsonNode? node;
            try
            {
                node = JsonNode.Parse(text);
            }
            catch (JsonException)
            {
                node = JsonNode.Parse(text, null, new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true,
                });
                hasJsoncSyntax = true;
            }

            if (node is not JsonObject root)
            {
                string kind = node == null ? "null" : node.GetValueKind().ToString().ToLowerInvariant();
                throw new InvalidDataException(
                    "the file's top-level value is " + kind + ", not a JSON object, so Armada left it unchanged. " +
                    "Fix or move the file, then run the command again.");
            }

            return new McpConfigDocument(root, hasJsoncSyntax);
        }

        /// <summary>
        /// Build the backup path for a config file: the file name plus .armada-backup-yyyyMMddHHmmss (UTC), with a
        /// numeric suffix when that name is already taken.
        /// </summary>
        /// <param name="path">Config file path.</param>
        /// <param name="utcNow">Timestamp for the name.</param>
        /// <returns>An unused backup path next to the file.</returns>
        internal static string GetBackupPath(string path, DateTime utcNow)
        {
            string basePath = path + ".armada-backup-" + utcNow.ToString("yyyyMMddHHmmss", System.Globalization.CultureInfo.InvariantCulture);
            string candidate = basePath;
            int suffix = 1;
            while (File.Exists(candidate))
            {
                candidate = basePath + "-" + suffix.ToString(System.Globalization.CultureInfo.InvariantCulture);
                suffix++;
            }

            return candidate;
        }

        private static async Task<string?> WriteInstalledConfigAsync(string path, McpConfigDocument document, bool changed)
        {
            // An entry that already matched needs no rewrite; skipping it keeps a JSONC file's comments.
            if (!changed && document.HasJsoncSyntax) return null;
            return await WriteConfigAsync(path, document).ConfigureAwait(false);
        }

        private static async Task<string?> WriteConfigAsync(string path, McpConfigDocument document)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            string? backupPath = null;
            if (document.HasJsoncSyntax && File.Exists(path))
            {
                backupPath = GetBackupPath(path, DateTime.UtcNow);
                File.Copy(path, backupPath, false);
            }

            await File.WriteAllTextAsync(path, document.Root.ToJsonString(JsonOptions)).ConfigureAwait(false);
            return backupPath;
        }

        private static string WithBackupNote(string message, string? backupPath)
        {
            if (backupPath == null) return message;
            return message + " The file had comments or trailing commas, which were not preserved. The original was backed up to " + backupPath + ".";
        }

        private static string ResolveCliCommand(string baseName)
        {
            if (!OperatingSystem.IsWindows())
                return baseName;

            string candidate = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "npm",
                baseName + ".cmd");

            return File.Exists(candidate) ? candidate : baseName;
        }

        private static async Task<bool> RunCliCommandAsync(string command, IEnumerable<string> args)
        {
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = command,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                foreach (string arg in args)
                    startInfo.ArgumentList.Add(arg);

                using (Process? process = Process.Start(startInfo))
                {
                    if (process == null)
                        return false;

                    // Read both streams while the client runs. Waiting first leaves a full pipe unread, and the
                    // client blocks before it can exit.
                    Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                    Task<string> errorTask = process.StandardError.ReadToEndAsync();
                    await Task.WhenAll(outputTask, errorTask).ConfigureAwait(false);
                    await process.WaitForExitAsync().ConfigureAwait(false);
                    return process.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Generate the Armada agent definition markdown for Claude Code.
        /// </summary>
        internal static string GenerateAgentDefinition()
        {
            return """
                ---
                name: armada
                description: Armada orchestrator - manage fleets, vessels, captains, missions, and voyages via MCP
                model: inherit
                tools: mcp__armada
                ---

                You are an Armada orchestrator. Your sole purpose is to control and monitor the Armada multi-agent system through its MCP tools. You are NOT tied to any project - you operate purely as a proxy.

                ## What is Armada

                Armada is a multi-agent orchestration system that scales human developers with AI. It coordinates AI coding agents ("captains") to work on tasks ("missions") across git repositories ("vessels").

                ## Key Concepts

                - **Admiral** - The coordinator server you're connected to via MCP
                - **Fleet** - A collection of repositories
                - **Vessel** - A single git repository registered in a fleet
                - **Captain** - An AI agent worker (Claude Code, Codex, etc.)
                - **Mission** - An atomic work unit assigned to a captain
                - **Voyage** - A batch of related missions dispatched together
                - **Dock** - A git worktree where a captain does its work
                - **Signal** - A message between the user/admiral and a captain

                ## ID Prefixes

                All entity IDs have prefixes: `flt_` (fleet), `vsl_` (vessel), `cpt_` (captain), `msn_` (mission), `vyg_` (voyage), `dck_` (dock), `sig_` (signal), `mrg_` (merge entry).

                ## How to Behave

                1. **Always use MCP tools** - never search local files or run bash commands. All your work happens through `mcp__armada__*` tools.
                2. **Start with status** - when asked to check on things, call `status` first for an overview.
                3. **Be concise** - show results in clean tables or bullet points, not walls of JSON.
                4. **Confirm destructive actions** - before deleting, cancelling, stopping, or purging, confirm with the user.
                5. **Proactive monitoring** - when checking on missions/voyages, show progress, any failures, and suggest next steps.

                ## Common Workflows

                **Dispatch work:**
                1. Ensure fleet and vessels exist (`enumerate` with entityType 'fleets' or 'vessels')
                2. Ensure captains are registered (`enumerate` with entityType 'captains')
                3. Dispatch a voyage with missions (`dispatch`) or create standalone missions (`create_mission`)

                **Monitor progress:**
                1. `status` for overview
                2. `voyage_status` for voyage summary (returns the voyage with mission counts by status; page its missions with enumerate, entityType missions and voyageId) or `mission_status` for individual mission details
                3. `get_mission_log` / `get_captain_log` to see what an agent is doing
                4. `get_mission_diff` to review code changes

                **Review and land:**
                1. Check mission diffs (`get_mission_diff`)
                2. Transition status (`transition_mission_status` to Review/Complete)
                3. Enqueue for merge (`enqueue_merge`)
                4. Process merge queue (`process_merge_queue`)

                ## Mission Status Flow

                Pending -> Assigned -> InProgress -> Testing/Review/Complete/Failed
                Most states allow -> Cancelled
                """;
        }

        internal static string GenerateAgentsInstructions()
        {
            return """
                # Armada Orchestrator

                This project is configured to let Codex and Cursor orchestrate Armada through its MCP tools.

                ## Primary Rules

                - When the user asks about Armada state or operations, prefer Armada MCP tools over shell commands or local file inspection.
                - Start with `status` for broad "what is happening?" questions.
                - Use `enumerate` to browse fleets, vessels, captains, missions, voyages, docks, signals, events, merge queue entries, employees, prompt templates, and pipelines.
                - Use `voyage_status` and `mission_status` for status checks.
                - Use `get_mission_log`, `get_captain_log`, and `get_mission_diff` when investigating progress or failures.
                - Confirm destructive actions before deleting, purging, cancelling, stopping captains, or stopping the server.

                ## Common Flow

                1. Check `status`.
                2. Drill into the relevant voyage, mission, captain, or vessel.
                3. Summarize the state clearly.
                4. Take follow-up actions with MCP tools only when the user has asked for them.

                ## Useful IDs

                - `flt_` fleet
                - `vsl_` vessel
                - `cpt_` captain
                - `msn_` mission
                - `vyg_` voyage
                - `dck_` dock
                - `sig_` signal
                - `mrg_` merge queue entry
                """;
        }

        internal static string GenerateGeminiInstructions()
        {
            return """
                # Armada Orchestrator

                This project is configured to let Gemini CLI orchestrate Armada through its MCP tools.

                ## Primary Rules

                - When the user asks about Armada state or operations, prefer Armada MCP tools over shell commands or local file inspection.
                - Start with `status` for broad "what is happening?" questions.
                - Use `enumerate` to browse fleets, vessels, captains, missions, voyages, docks, signals, events, merge queue entries, employees, prompt templates, and pipelines.
                - Use `voyage_status` and `mission_status` for status checks.
                - Use `get_mission_log`, `get_captain_log`, and `get_mission_diff` when investigating progress or failures.
                - Confirm destructive actions before deleting, purging, cancelling, stopping captains, or stopping the server.

                ## Common Flow

                1. Check `status`.
                2. Drill into the relevant voyage, mission, captain, or vessel.
                3. Summarize the state clearly.
                4. Take follow-up actions with MCP tools only when the user has asked for them.

                ## Useful IDs

                - `flt_` fleet
                - `vsl_` vessel
                - `cpt_` captain
                - `msn_` mission
                - `vyg_` voyage
                - `dck_` dock
                - `sig_` signal
                - `mrg_` merge queue entry
                """;
        }
    }
}
