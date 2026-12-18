namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;
    using Armada.Server.Mcp.Tools;
    using Voltaic.Core;

    /// <summary>
    /// Makes the ambient context the MCP transport sets for an authenticated caller, so that a tool can be called in process
    /// as that caller.
    /// </summary>
    public static class McpCaller
    {
        /// <summary>
        /// The context of a caller.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>The context.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="caller"/> is null.</exception>
        public static RpcCallContext Context(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Dictionary<string, string> claims = new Dictionary<string, string>
            {
                ["tenantId"] = caller.TenantId ?? String.Empty,
                ["userId"] = caller.UserId ?? String.Empty,
                ["isAdmin"] = caller.IsAdmin ? "true" : "false",
                ["isTenantAdmin"] = caller.IsTenantAdmin ? "true" : "false",
                ["authMethod"] = caller.AuthMethod ?? "Mcp"
            };
            if (caller.MissionId != null) claims["missionId"] = caller.MissionId;
            if (caller.ConversationId != null) claims["conversationId"] = caller.ConversationId;
            McpToolHelpers.AddRunClaims(claims, caller);
            return new RpcCallContext(caller.UserId, claims);
        }
    }
}
