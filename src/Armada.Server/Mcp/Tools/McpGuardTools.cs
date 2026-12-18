namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using Armada.Core.Services;

    /// <summary>
    /// The MCP tool that explains the guards. Changing one is a person's act and has no tool; the list of trips is the enumerate
    /// type guard_events.
    /// </summary>
    public static class McpGuardTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Register the tool.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="guards">Guard service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, GuardService guards)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(guards);

            register("explain_guard",
                "Which guard limits apply to an employee or a lineage, where each comes from, how much of it is used, and what the guard does when it trips. A run that names neither asks about itself. The guard field of a GuardTripped refusal is the name to ask for. Only a person changes a limit.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        guard = new { type = "string", description = "One guard by name, for example HopLimit; none for all of them" },
                        employeeId = new { type = "string", description = "Employee ID or name" },
                        lineageId = new { type = "string", description = "Lineage ID (lin_ prefix)" }
                    }
                },
                async args =>
                {
                    GuardToolArgs request = args.HasValue ? JsonSerializer.Deserialize<GuardToolArgs>(args.Value, _JsonOptions) ?? new GuardToolArgs() : new GuardToolArgs();
                    return await guards.ExplainAsync(McpToolHelpers.ResolveCallerContext(), request.Guard, request.EmployeeId, request.LineageId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }
    }
}
