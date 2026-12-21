namespace Armada.Server.Mcp
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Server.Mcp.Tools;
    using Voltaic.Core;
    using Voltaic.Mcp;

    /// <summary>
    /// Sends a caller of <c>tools/list</c> the tools of its duty and authority inside a token budget, and answers the search
    /// tool and the two tools that call the rest. Voltaic has no hook for either, so its methods are wrapped the way
    /// <see cref="McpRequiredArgumentGuard"/> wraps <c>tools/call</c>.
    /// </summary>
    public static class McpToolListFilter
    {
        #region Public-Members

        /// <summary>
        /// The MCP method that lists tools.
        /// </summary>
        public const string ToolsListMethod = "tools/list";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Install the filter on the Admiral's MCP server, after every other wrapper of <c>tools/call</c>.
        /// </summary>
        /// <param name="server">Server, before it starts to listen.</param>
        /// <param name="authority">Authority service.</param>
        /// <param name="employees">Employees offered as tools.</param>
        /// <param name="database">Database driver, to read the duty of a mission's stage.</param>
        /// <returns>False when the library's methods could not be read, and then every caller sees every tool and the check at the
        /// call still holds.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool Install(McpHttpServer server, AuthorityService authority, EmployeeToolService employees, DatabaseDriver database)
        {
            ArgumentNullException.ThrowIfNull(server);
            ArgumentNullException.ThrowIfNull(authority);
            ArgumentNullException.ThrowIfNull(employees);
            ArgumentNullException.ThrowIfNull(database);
            Func<RpcParameters, CancellationToken, Task<object>>? list = VoltaicMethodTable.Find(server, ToolsListMethod);
            Func<RpcParameters, CancellationToken, Task<object>>? call = VoltaicMethodTable.Find(server, McpRequiredArgumentGuard.ToolsCallMethod);
            if (list == null || call == null) return false;

            McpToolCatalog catalog = new McpToolCatalog(list, authority, employees, database);
            server.RegisterMethod(ToolsListMethod, async (RpcParameters? parameters, CancellationToken token) =>
                (object)await catalog.PageAsync(McpToolHelpers.ResolveCallerContext(), parameters?.HasValue == true ? parameters.GetString("cursor") : null, server.PageSize, token).ConfigureAwait(false));
            server.RegisterMethod(McpRequiredArgumentGuard.ToolsCallMethod, (RpcParameters? parameters, CancellationToken token) => CallAsync(catalog, call, parameters!, token));
            return true;
        }

        #endregion

        #region Private-Methods

        private static async Task<object> CallAsync(McpToolCatalog catalog, Func<RpcParameters, CancellationToken, Task<object>> call, RpcParameters parameters, CancellationToken token)
        {
            if (parameters?.HasValue != true || Parse(parameters.RawJson) is not JsonObject sent || !ToolOffers.IsReach(Text(sent["name"]))) return await call(parameters!, token).ConfigureAwait(false);
            string through = Text(sent["name"])!;
            string arguments = sent["arguments"]?.ToJsonString() ?? "{}";
            if (through != ToolOffers.FindTool)
            {
                FoundToolCall? found = FoundToolCall.Read(through, arguments);
                if (found == null) return Refuse("Give name, the tool to run, and arguments, a JSON object. Find the tool with " + ToolOffers.FindTool + ".");
                string? refusal = await catalog.RefusalAsync(McpToolHelpers.ResolveCallerContext(), through, found.Name, token).ConfigureAwait(false);
                if (refusal != null) return Refuse(refusal);
                JsonNode? inner = Parse(found.ArgumentsJson);
                if (inner is not JsonObject) return Refuse("arguments must be a JSON object.");
                // The rest of the request, such as a progress token, goes with it.
                sent["name"] = found.Name;
                sent["arguments"] = inner;
                return await call(new RpcParameters(sent.ToJsonString()), token).ConfigureAwait(false);
            }

            FindToolsArgs? search = null;
            try
            {
                search = JsonSerializer.Deserialize<FindToolsArgs>(arguments);
            }
            catch (JsonException)
            {
            }

            if (String.IsNullOrWhiteSpace(search?.Query)) return Refuse(ToolOffers.FindTool + " only searches: give query, the name of a tool or a few words. The answer says how to call what it finds.");
            ToolSearchResult result = await catalog.SearchAsync(McpToolHelpers.ResolveCallerContext(), search!.Query!, search.Offset ?? 0, token).ConfigureAwait(false);
            return McpToolCallResult.FromText(McpToolCatalog.Render(result));
        }

        private static object Refuse(string message)
        {
            return McpToolCallAdapter.ToTransportResult(McpToolError.InvalidArgument(message));
        }

        private static string? Text(JsonNode? node)
        {
            return node is JsonValue value && value.TryGetValue(out string? text) ? text : null;
        }

        private static JsonNode? Parse(string? json)
        {
            if (String.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonNode.Parse(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        #endregion
    }
}
