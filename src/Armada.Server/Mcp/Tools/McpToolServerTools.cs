namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Server.ToolServers;

    /// <summary>
    /// MCP tools of tool servers (AG-6.10, AG-6.21): register, change, remove and probe one, and grant it to an employee under
    /// UseToolServer. No authority kind covers them, so an employee's call becomes a proposal that shows the command or
    /// address, the hosts and the effect class. Listing is the enumerate type tool_servers.
    /// </summary>
    public static class McpToolServerTools
    {
        #region Private-Members

        private const string _Unavailable = "Tool servers are not available on this Admiral.";

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private static readonly object _ToolServerId = new { type = "string", description = "Tool server ID (tls_ prefix) or name" };
        private static readonly object _EmployeeId = new { type = "string", description = "Employee ID (emp_ prefix) or name" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="access">Tool server acts, or null when this Admiral has none: each tool then answers unavailable.</param>
        /// <exception cref="ArgumentNullException">Thrown when register is null.</exception>
        public static void Register(RegisterToolDelegate register, ToolServerAccess? access)
        {
            ArgumentNullException.ThrowIfNull(register);
            object references = new
            {
                type = "array",
                maxItems = ToolServer.MaxListItems,
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "The variable or header name" },
                        secret = new { type = "string", description = "The vault secret that holds its value, by id (sec_) or name. Never a value." }
                    },
                    required = new[] { "name", "secret" }
                }
            };
            Dictionary<string, object> fields = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["name"] = new { type = "string", description = "Letters, digits, '-' and '_'; not containing armada" },
                ["description"] = new { type = "string" },
                ["transport"] = new { type = "string", @enum = Enum.GetNames<ToolServerTransportEnum>(), description = "Stdio: a command the host starts. Http: a streamable HTTP address, checked by the outbound address policy." },
                ["command"] = new { type = "string", description = "Stdio only: the command, without arguments" },
                ["arguments"] = new { type = "array", items = new { type = "string" }, maxItems = ToolServer.MaxListItems, description = "Stdio only" },
                ["url"] = new { type = "string", description = "Http only" },
                ["environment"] = references,
                ["headers"] = references,
                ["allowedTools"] = new { type = "array", items = new { type = "string" }, maxItems = ToolServer.MaxListItems, description = "The tools a run may use; empty for all" },
                ["hosts"] = new { type = "array", items = new { type = "string" }, maxItems = ToolServer.MaxListItems, description = "Where it may run: admiral and Harbor IDs (hbr_). Default admiral." },
                ["effectClass"] = new { type = "string", @enum = Enum.GetNames<ToolServerEffectClassEnum>(), description = "What its tools can do, assigned by a person: ReadOnly, Writes or Outward. A shadow run gets ReadOnly servers only." }
            };
            Dictionary<string, object> changes = new Dictionary<string, object>(StringComparer.Ordinal) { ["toolServerId"] = _ToolServerId };
            foreach (KeyValuePair<string, object> field in fields) changes.Add(field.Key, field.Value);

            register("register_tool_server",
                "Register an MCP tool server for employees of this tenant. Nothing uses it until it is granted with grant_tool_server. A server that needs a vault secret (environment or headers) receives it only when a person grants the secret to it with a secret grant. An employee's call becomes a proposal.",
                new { type = "object", properties = fields, required = new[] { "name", "transport", "effectClass" } },
                args => RunAsync(access, async a =>
                {
                    ToolServerToolArgs request = Read(args);
                    return Answer(await a.CreateAsync(McpToolHelpers.ResolveCallerContext(), Fields(request), McpToolHelpers.CallToken).ConfigureAwait(false));
                }));

            register("update_tool_server",
                "Change a tool server; a field left out is kept. A new command, address or transport sets its health back to Unknown. An employee's call becomes a proposal.",
                new { type = "object", properties = changes, required = new[] { "toolServerId" } },
                args => RunAsync(access, async a =>
                {
                    ToolServerToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.ToolServerId)) return McpToolError.InvalidArgument("toolServerId is required");
                    return Answer(await a.UpdateAsync(McpToolHelpers.ResolveCallerContext(), request.ToolServerId, Fields(request), McpToolHelpers.CallToken).ConfigureAwait(false));
                }));

            register("remove_tool_server",
                "Remove a tool server and every grant of it. Runs that have it keep it until they end. An employee's call becomes a proposal.",
                new { type = "object", properties = new { toolServerId = _ToolServerId }, required = new[] { "toolServerId" } },
                args => RunAsync(access, async a => Answer(await a.DeleteAsync(McpToolHelpers.ResolveCallerContext(), Read(args).ToolServerId, McpToolHelpers.CallToken).ConfigureAwait(false))));

            register("probe_tool_server",
                "Ask a tool server for its tools and record its health: Healthy, Unhealthy, or NotProbed for a stdio server that runs only on Harbors.",
                new { type = "object", properties = new { toolServerId = _ToolServerId }, required = new[] { "toolServerId" } },
                args => RunAsync(access, async a => Answer(await a.ProbeAsync(McpToolHelpers.ResolveCallerContext(), Read(args).ToolServerId, McpToolHelpers.CallToken).ConfigureAwait(false))));

            register("grant_tool_server",
                "Give a tool server to an employee under UseToolServer; its runs get the server from then on. Granting it again changes nothing. An employee's call becomes a proposal.",
                new { type = "object", properties = new { employeeId = _EmployeeId, toolServerId = _ToolServerId }, required = new[] { "employeeId", "toolServerId" } },
                args => RunAsync(access, async a =>
                {
                    ToolServerToolArgs request = Read(args);
                    return Answer(await a.GrantAsync(McpToolHelpers.ResolveCallerContext(), request.EmployeeId, request.ToolServerId, McpToolHelpers.CallToken).ConfigureAwait(false));
                }));

            register("revoke_tool_server_grant",
                "Take a tool server away from an employee. A run that has it keeps it until it ends. An employee's call becomes a proposal.",
                new { type = "object", properties = new { employeeId = _EmployeeId, toolServerId = _ToolServerId }, required = new[] { "employeeId", "toolServerId" } },
                args => RunAsync(access, async a =>
                {
                    ToolServerToolArgs request = Read(args);
                    return Answer(await a.RevokeAsync(McpToolHelpers.ResolveCallerContext(), request.EmployeeId, request.ToolServerId, McpToolHelpers.CallToken).ConfigureAwait(false));
                }));
        }

        #endregion

        #region Private-Methods

        private static async Task<object> RunAsync(ToolServerAccess? access, Func<ToolServerAccess, Task<object>> act)
        {
            return access == null ? McpToolError.Unavailable(_Unavailable) : await act(access).ConfigureAwait(false);
        }

        private static object Answer(ToolServerOutcome outcome)
        {
            if (outcome.Value != null) return outcome.Value;
            string message = outcome.Message ?? "Not done";
            if (outcome.Code != null) return new McpToolError(McpToolErrorCodeEnum.Forbidden, message, outcome.Code);
            if (outcome.Status == 404) return McpToolError.NotFound(message);
            return outcome.Status == 409 ? McpToolError.Conflict(message) : McpToolError.InvalidArgument(message);
        }

        private static ToolServerRequest Fields(ToolServerToolArgs args)
        {
            return new ToolServerRequest
            {
                Name = args.Name,
                Description = args.Description,
                Transport = args.Transport,
                Command = args.Command,
                Arguments = args.Arguments,
                Url = args.Url,
                Environment = args.Environment,
                Headers = args.Headers,
                AllowedTools = args.AllowedTools,
                Hosts = args.Hosts,
                EffectClass = args.EffectClass
            };
        }

        private static ToolServerToolArgs Read(JsonElement? args)
        {
            if (!args.HasValue) return new ToolServerToolArgs();
            return JsonSerializer.Deserialize<ToolServerToolArgs>(args.Value, _JsonOptions) ?? new ToolServerToolArgs();
        }

        #endregion
    }
}
