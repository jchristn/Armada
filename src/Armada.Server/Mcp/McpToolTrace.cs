namespace Armada.Server.Mcp
{
    using System;
    using System.Diagnostics;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Mcp.Tools;

    /// <summary>
    /// Runs a tool call of a captain under a span of its run, found by the run token the call carries (AG-9.7). The span names the
    /// tool and says whether it worked. It never carries arguments or the answer.
    /// </summary>
    internal static class McpToolTrace
    {
        internal static Func<JsonElement?, Task<object>> Wrap(DatabaseDriver database, string name, Func<JsonElement?, Task<object>> handler)
        {
            return async args =>
            {
                AuthContext? caller = McpToolHelpers.ResolveCallerContext();
                if (caller == null || !CallerKinds.IsRun(caller)) return await handler(args).ConfigureAwait(false);
                Activity? run = HeldSpans.Find(caller.TurnId) ?? HeldSpans.Find(caller.MissionId);
                await LineageTrace.EnsureAsync(database, caller.LineageId, McpToolHelpers.CallToken).ConfigureAwait(false);
                RunWork work = RunWork.Of(caller);
                using IDisposable scope = RunLogScope.Push(work);
                using Activity? span = LineageTrace.Start(LineageTrace.ToolCallSpan, work, ActivityKind.Server, null, run);
                span?.SetTag("armada.tool", name);
                try
                {
                    object answer = await handler(args).ConfigureAwait(false);
                    span?.SetTag("outcome", answer is McpToolError refused ? "refused_" + TelemetryLabel.Name(refused.ErrorCode) : "ok");
                    return answer;
                }
                catch (Exception)
                {
                    span?.SetTag("outcome", "failed");
                    span?.SetStatus(ActivityStatusCode.Error);
                    throw;
                }
            };
        }
    }
}
