namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Mcp.Tools;
    using Voltaic.Core;
    using Voltaic.Mcp;

    /// <summary>
    /// Offers employees as tools on the Admiral's MCP server (AG-4.15). Voltaic registers tools once for every caller, so the
    /// tools of each caller are added to its own list by <see cref="McpToolCatalog"/>, and their calls arrive through <see cref="McpHttpServer.UnknownToolHandler"/>.
    /// </summary>
    public static class McpEmployeeToolHost
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Answer the calls on the Admiral's MCP server, after the unknown tool handler.
        /// </summary>
        /// <param name="server">Server, before it starts to listen.</param>
        /// <param name="tools">Employee tool service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Install(McpHttpServer server, EmployeeToolService tools)
        {
            ArgumentNullException.ThrowIfNull(server);
            ArgumentNullException.ThrowIfNull(tools);
            Func<McpUnknownToolCall, CancellationToken, Task<McpToolCallResult?>>? unknown = server.UnknownToolHandler;
            server.UnknownToolHandler = async (call, token) =>
            {
                McpToolCallResult? answered = await AnswerAsync(tools, call, token).ConfigureAwait(false);
                if (answered != null) return answered;
                return unknown == null ? null : await unknown(call, token).ConfigureAwait(false);
            };
        }

        /// <summary>
        /// The employees a caller may ask, as tools of its own list.
        /// </summary>
        /// <param name="tools">Employee tool service.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tools.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tools or caller is null.</exception>
        public static async Task<List<ToolDefinition>> ListAsync(EmployeeToolService tools, AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tools);
            return (await tools.ListForAsync(caller, token).ConfigureAwait(false)).Select(Definition).ToList();
        }

        #endregion

        #region Private-Methods

        private static async Task<McpToolCallResult?> AnswerAsync(EmployeeToolService tools, McpUnknownToolCall call, CancellationToken token)
        {
            if (String.IsNullOrEmpty(call.Name) || call.Name.StartsWith(EmployeeToolService.ReservedPrefix, StringComparison.Ordinal)) return null;
            AuthContext caller = McpCallerClaims.Read(call.Caller?.Claims, call.Caller?.Principal) ?? McpToolHelpers.ResolveCallerContext();
            EmployeeToolCall arguments = Arguments(call.Arguments);
            try
            {
                AgentTask? task = await tools.CallAsync(caller, call.Name, arguments, token).ConfigureAwait(false);
                if (task == null) return null;
                string text = task.State == Armada.Core.Enums.AgentTaskStateEnum.Completed && task.ResultText != null
                    ? task.ResultText
                    : task.ErrorText != null
                        ? "The task " + task.Id + " ended " + task.State + ": " + task.ErrorText
                        : "The task " + task.Id + " is " + task.State + ". Follow it with get_agent_task.";
                McpToolCallResult result = McpToolCallResult.FromText(text);
                result.StructuredContent = new EmployeeToolAnswer { TaskId = task.Id, State = task.State.ToString(), Result = task.ResultText, Error = task.ErrorText };
                result.IsError = task.State == Armada.Core.Enums.AgentTaskStateEnum.Failed || task.State == Armada.Core.Enums.AgentTaskStateEnum.Rejected;
                return result;
            }
            catch (ArgumentException ex)
            {
                return (McpToolCallResult)McpToolCallAdapter.ToTransportResult(McpToolError.InvalidArgument(ex.Message));
            }
        }

        private static EmployeeToolCall Arguments(RpcParameters? parameters)
        {
            string? json = parameters?.RawJson;
            if (String.IsNullOrWhiteSpace(json)) return new EmployeeToolCall();
            try
            {
                return JsonSerializer.Deserialize<EmployeeToolCall>(json, _Json) ?? new EmployeeToolCall();
            }
            catch (JsonException)
            {
                return new EmployeeToolCall();
            }
        }

        private static ToolDefinition Definition(EmployeeToolOffer offer)
        {
            return new ToolDefinition
            {
                Name = offer.ToolName,
                Description = offer.Description,
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        text = new { type = "string", description = "What you ask" },
                        title = new { type = "string", description = "Short title; defaults to the first line of text" }
                    },
                    required = new[] { "text" }
                }
            };
        }

        #endregion
    }
}
