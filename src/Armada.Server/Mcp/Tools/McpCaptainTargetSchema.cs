namespace Armada.Server.Mcp.Tools
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The shared JSON schema of a <c>CaptainTarget</c> argument, used by dispatch, create_mission, the voyage assignment
    /// rows, pipeline stages and preview_captain_selection so every tool describes targets the same way.
    /// </summary>
    public static class McpCaptainTargetSchema
    {
        /// <summary>
        /// Build the schema object.
        /// </summary>
        /// <param name="description">Description shown for the argument.</param>
        /// <returns>The schema.</returns>
        public static object Build(string description)
        {
            return new
            {
                type = "object",
                description = description,
                properties = new
                {
                    kind = new { type = "string", @enum = Enum.GetNames<CaptainTargetKindEnum>(), description = "Captain (captainId), Login (any captain on loginId) or Runtime (any captain of runtime, and of model when given)" },
                    captainId = new { type = "string" },
                    loginId = new { type = "string" },
                    runtime = new { type = "string", @enum = Enum.GetNames<AgentRuntimeEnum>() },
                    model = new { type = "string" },
                    strategy = new { type = "string", @enum = Enum.GetNames<CaptainSelectionStrategyEnum>(), description = "MostRemainingAllowance is lowest usage, MostUsedAllowance drains one login first. Omit for the server setting" },
                    strict = new { type = "boolean", description = "Wait for a match instead of falling back" }
                },
                required = new[] { "kind" }
            };
        }
    }
}
