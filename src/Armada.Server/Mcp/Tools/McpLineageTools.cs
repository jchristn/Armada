namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The MCP tool that reads a lineage. The list is the enumerate type lineages.
    /// </summary>
    public static class McpLineageTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Register the tool.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="lineages">Lineage service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, LineageService lineages)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(lineages);

            register("get_lineage",
                "Read a lineage: what one piece of work caused, with its missions, the lineages it opened, the totals of its root and the freeze that holds it.",
                new { type = "object", properties = new { lineageId = new { type = "string", description = "Lineage ID (lin_ prefix)" } }, required = new[] { "lineageId" } },
                async args =>
                {
                    LineageToolArgs request = args.HasValue ? JsonSerializer.Deserialize<LineageToolArgs>(args.Value, _JsonOptions) ?? new LineageToolArgs() : new LineageToolArgs();
                    if (String.IsNullOrWhiteSpace(request.LineageId)) return McpToolError.InvalidArgument("lineageId is required");
                    return await lineages.ReadAsync(McpToolHelpers.ResolveCallerContext(), request.LineageId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }
    }
}
