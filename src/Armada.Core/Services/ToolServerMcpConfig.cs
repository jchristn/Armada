namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json.Nodes;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Writes a run's tool servers (AG-6.10) into the MCP configuration <see cref="CaptainLaunchIsolationPlanner"/> plans for
    /// each harness, beside Armada's own entry. Every place it writes is the launch's own: the per-launch directory, a
    /// command-line override, an environment variable, or a project file removed when the process exits.
    /// </summary>
    public static class ToolServerMcpConfig
    {
        /// <summary>
        /// How the variables begin that hold the secret headers Codex sends to a tool server.
        /// </summary>
        public const string CodexHeaderVariablePrefix = "ARMADA_TOOL_HEADER_";

        private static readonly System.Text.RegularExpressions.Regex _CodexExclude = new System.Text.RegularExpressions.Regex(
            "shell_environment_policy(?:(?!\\n\\s*\\[)[\\s\\S])*?\\bexclude\\s*=\\s*\\[(?<items>[^\\]]*)\\]", System.Text.RegularExpressions.RegexOptions.Compiled);

        /// <summary>
        /// Claude Code: entries in the strict <c>--mcp-config</c> document, and the tools a server may not use left out by
        /// <c>--disallowedTools</c>.
        /// </summary>
        /// <param name="entries">The run's servers.</param>
        /// <param name="servers">The document's mcpServers object.</param>
        /// <param name="plan">The plan, for arguments.</param>
        public static void AddClaudeCode(IReadOnlyList<ToolServerLaunchEntry> entries, JsonObject servers, CaptainLaunchIsolationPlan plan)
        {
            List<string> denied = new List<string>();
            foreach (ToolServerLaunchEntry entry in entries ?? new List<ToolServerLaunchEntry>())
            {
                servers[entry.Name] = entry.Transport == ToolServerTransportEnum.Http
                    ? new JsonObject { ["type"] = "http", ["url"] = entry.Url }
                    : new JsonObject { ["type"] = "stdio", ["command"] = entry.Command, ["args"] = Array(entry.Arguments) };
                AddSecrets((JsonObject)servers[entry.Name]!, entry, "env");
                denied.AddRange(entry.DeniedTools.Select(t => "mcp__" + entry.Name + "__" + t));
            }

            if (denied.Count == 0) return;
            plan.ExtraArguments.Add("--disallowedTools");
            plan.ExtraArguments.Add(String.Join(",", denied));
        }

        /// <summary>
        /// Codex: one <c>-c mcp_servers.name={...}</c> override per server, with <c>enabled_tools</c> when the server has
        /// allowed tools. A name that the host's config.toml already uses is skipped: the host entry stays switched off.
        /// </summary>
        /// <param name="entries">The run's servers.</param>
        /// <param name="hostNames">Server names in the host's config.toml.</param>
        /// <param name="directory">The run's private directory, for start scripts that hold secrets.</param>
        /// <param name="hostConfigToml">The host's config.toml, whose list of variables kept from shell commands stays in force, or null.</param>
        /// <param name="plan">The plan, for arguments.</param>
        public static void AddCodex(IReadOnlyList<ToolServerLaunchEntry> entries, List<string> hostNames, string directory, string? hostConfigToml, CaptainLaunchIsolationPlan plan)
        {
            int variables = 0;
            foreach (ToolServerLaunchEntry entry in entries ?? new List<ToolServerLaunchEntry>())
            {
                if (hostNames.Contains(entry.Name) || !CaptainThreadMcpPlanner.IsBareTomlKey(entry.Name)) continue;
                StringBuilder table = new StringBuilder("{ ");
                if (entry.Transport == ToolServerTransportEnum.Http)
                {
                    table.Append("url = ").Append(Toml(entry.Url ?? ""));
                    if (entry.SecretHeaders.Count > 0)
                    {
                        List<string> headers = new List<string>();
                        foreach (KeyValuePair<string, string> header in entry.SecretHeaders)
                        {
                            string variable = CodexHeaderVariablePrefix + (variables++).ToString(System.Globalization.CultureInfo.InvariantCulture);
                            plan.EnvironmentOverrides[variable] = header.Value;
                            headers.Add(Toml(header.Key) + " = " + Toml(variable));
                        }

                        table.Append(", env_http_headers = { ").Append(String.Join(", ", headers)).Append(" }");
                    }
                }
                else
                {
                    ToolServerStart start = ToolServerStart.For(entry, directory, plan);
                    table.Append("command = ").Append(Toml(start.Command)).Append(", args = [").Append(String.Join(", ", start.Arguments.Select(Toml))).Append(']');
                }

                if (entry.AllowedTools.Count > 0) table.Append(", enabled_tools = [").Append(String.Join(", ", entry.AllowedTools.Select(Toml))).Append(']');
                table.Append(" }");
                plan.ExtraArguments.Add("-c");
                plan.ExtraArguments.Add("mcp_servers." + entry.Name + "=" + table);
            }

            if (variables == 0) return;
            // Codex sends the headers itself; its shell commands do not inherit the variables they come from.
            List<string> kept = new List<string> { Toml(CodexHeaderVariablePrefix + "*") };
            System.Text.RegularExpressions.Match host = _CodexExclude.Match(hostConfigToml ?? "");
            if (host.Success) kept.AddRange(host.Groups["items"].Value.Split(',').Select(i => i.Trim()).Where(i => i.Length > 1 && (i[0] == '"' || i[0] == '\'') && i[^1] == i[0]));
            plan.ExtraArguments.Add("-c");
            plan.ExtraArguments.Add("shell_environment_policy.exclude=[" + String.Join(", ", kept) + "]");
        }

        /// <summary>
        /// Gemini: entries in the scoped system settings file, with <c>includeTools</c> when the server has allowed tools.
        /// </summary>
        /// <param name="entries">The run's servers.</param>
        /// <param name="servers">The settings file's mcpServers object.</param>
        /// <returns>The names written, for <c>--allowed-mcp-server-names</c>.</returns>
        public static List<string> AddGemini(IReadOnlyList<ToolServerLaunchEntry> entries, JsonObject servers)
        {
            List<string> names = new List<string>();
            foreach (ToolServerLaunchEntry entry in entries ?? new List<ToolServerLaunchEntry>())
            {
                JsonObject server = entry.Transport == ToolServerTransportEnum.Http
                    ? new JsonObject { ["httpUrl"] = entry.Url }
                    : new JsonObject { ["command"] = entry.Command, ["args"] = Array(entry.Arguments) };
                AddSecrets(server, entry, "env");
                if (entry.AllowedTools.Count > 0) server["includeTools"] = Array(entry.AllowedTools);
                servers[entry.Name] = server;
                names.Add(entry.Name);
            }

            return names;
        }

        /// <summary>
        /// Cursor and pi: entries keyed by name in the project mcpServers object (command and args, or url).
        /// </summary>
        /// <param name="entries">The run's servers.</param>
        /// <param name="directory">The run's private directory, for start scripts that hold secrets.</param>
        /// <param name="plan">The plan, for those scripts.</param>
        /// <param name="servers">The mcpServers object.</param>
        public static void AddKeyed(IReadOnlyList<ToolServerLaunchEntry> entries, string directory, CaptainLaunchIsolationPlan plan, JsonObject servers)
        {
            foreach (ToolServerLaunchEntry entry in entries ?? new List<ToolServerLaunchEntry>())
            {
                if (entry.Transport == ToolServerTransportEnum.Http)
                {
                    servers[entry.Name] = new JsonObject { ["url"] = entry.Url };
                    continue;
                }

                ToolServerStart start = ToolServerStart.For(entry, directory, plan);
                servers[entry.Name] = new JsonObject { ["command"] = start.Command, ["args"] = Array(start.Arguments) };
            }
        }

        /// <summary>
        /// Mux: entries in the strict scoped server document.
        /// </summary>
        /// <param name="entries">The run's servers.</param>
        /// <param name="directory">The run's private directory, for start scripts that hold secrets.</param>
        /// <param name="plan">The plan, for those scripts.</param>
        /// <param name="servers">The document's servers array.</param>
        public static void AddMux(IReadOnlyList<ToolServerLaunchEntry> entries, string directory, CaptainLaunchIsolationPlan plan, JsonArray servers)
        {
            foreach (ToolServerLaunchEntry entry in entries ?? new List<ToolServerLaunchEntry>())
            {
                if (entry.Transport == ToolServerTransportEnum.Http && Uri.TryCreate(entry.Url, UriKind.Absolute, out Uri? uri))
                {
                    JsonObject server = new JsonObject { ["name"] = entry.Name, ["transport"] = "http", ["url"] = uri.GetLeftPart(UriPartial.Authority), ["mcpPath"] = uri.AbsolutePath };
                    // The document is a private file of the run. Mux sends one header.
                    foreach (KeyValuePair<string, string> header in entry.SecretHeaders.Take(1))
                        server["auth"] = new JsonObject { ["type"] = "apikey", ["apiKeyHeader"] = header.Key, ["apiKeyValue"] = header.Value };
                    servers.Add(server);
                }
                else if (entry.Transport == ToolServerTransportEnum.Stdio)
                {
                    ToolServerStart start = ToolServerStart.For(entry, directory, plan);
                    servers.Add(new JsonObject { ["name"] = entry.Name, ["transport"] = "stdio", ["command"] = start.Command, ["args"] = Array(start.Arguments) });
                }
            }
        }

        /// <summary>
        /// OpenCode: entries in the <c>mcp</c> object of <c>OPENCODE_CONFIG_CONTENT</c>.
        /// </summary>
        /// <param name="entries">The run's servers.</param>
        /// <param name="directory">The run's private directory, for start scripts that hold secrets.</param>
        /// <param name="plan">The plan, for those scripts.</param>
        /// <param name="mcp">The mcp object.</param>
        public static void AddOpenCode(IReadOnlyList<ToolServerLaunchEntry> entries, string directory, CaptainLaunchIsolationPlan plan, JsonObject mcp)
        {
            foreach (ToolServerLaunchEntry entry in entries ?? new List<ToolServerLaunchEntry>())
            {
                if (entry.Transport == ToolServerTransportEnum.Http)
                {
                    mcp[entry.Name] = new JsonObject { ["type"] = "remote", ["url"] = entry.Url, ["enabled"] = true };
                }
                else
                {
                    // The document is a variable that the run's own commands inherit, so no value goes into it.
                    ToolServerStart start = ToolServerStart.For(entry, directory, plan);
                    List<string> command = new List<string> { start.Command };
                    command.AddRange(start.Arguments);
                    mcp[entry.Name] = new JsonObject { ["type"] = "local", ["command"] = Array(command), ["enabled"] = true };
                }
            }
        }

        private static void AddSecrets(JsonObject server, ToolServerLaunchEntry entry, string environmentKey)
        {
            Dictionary<string, string> values = entry.Transport == ToolServerTransportEnum.Http ? entry.SecretHeaders : entry.SecretEnvironment;
            if (values.Count == 0) return;
            JsonObject held = new JsonObject();
            foreach (KeyValuePair<string, string> value in values) held[value.Key] = value.Value;
            server[entry.Transport == ToolServerTransportEnum.Http ? "headers" : environmentKey] = held;
        }

        private static JsonArray Array(IEnumerable<string> items)
        {
            JsonArray array = new JsonArray();
            foreach (string item in items) array.Add(item);
            return array;
        }

        private static string Toml(string value)
        {
            StringBuilder text = new StringBuilder("\"");
            foreach (char c in value)
            {
                if (c == '"') text.Append("\\\"");
                else if (c == '\\') text.Append("\\\\");
                else if (c < 0x20) text.Append("\\u").Append(((int)c).ToString("X4"));
                else text.Append(c);
            }

            return text.Append('"').ToString();
        }
    }
}
