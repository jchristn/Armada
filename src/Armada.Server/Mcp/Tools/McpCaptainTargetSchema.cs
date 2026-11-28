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
                    kind = new { type = "string", @enum = Enum.GetNames<CaptainTargetKindEnum>(), description = "Captain (captainId), Login (loginId: any captain on that login) or Runtime (runtime, optional model: any captain of that runtime)" },
                    captainId = new { type = "string", description = "Captain ID for kind Captain" },
                    loginId = new { type = "string", description = "Runtime login ID for kind Login" },
                    runtime = new { type = "string", @enum = Enum.GetNames<AgentRuntimeEnum>(), description = "Runtime for kind Runtime" },
                    model = new { type = "string", description = "Optional exact model for kind Runtime" },
                    strategy = new { type = "string", @enum = Enum.GetNames<CaptainSelectionStrategyEnum>(), description = "Selection strategy; MostRemainingAllowance is Lowest usage per login, MostUsedAllowance is Drain one login first. Omit for the server setting" },
                    strict = new { type = "boolean", description = "Wait for a matching captain instead of falling back (default false)" }
                },
                required = new[] { "kind" }
            };
        }
    }
}
