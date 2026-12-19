namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The Armada MCP tools each mission duty is shown up front. A captain's prompt names a handful of Armada tools
    /// (handoff artifacts, memory, the mission's own status, and for the Recorder the voyage record); sending the schemas
    /// of the whole catalog (175 tools) on every model turn costs tens of thousands of input tokens and makes small models
    /// pick the wrong tool. The scope changes exposure only: every tool the caller's token permits stays callable, and
    /// the rest of the catalog is found through tool discovery. The Admiral passes the scope to the runtime in
    /// <see cref="EnvironmentVariable"/>.
    /// </summary>
    public static class DutyToolScope
    {
        #region Public-Members

        /// <summary>
        /// Environment variable the Admiral sets on a mission launch to the comma-separated Armada MCP tools the duty
        /// is shown up front. The API endpoint runtime reads it; a Harbor receives it in the launch environment.
        /// </summary>
        public const string EnvironmentVariable = "ARMADA_MCP_TOOL_SCOPE";

        /// <summary>
        /// Estimated schema tokens of the API endpoint runtime's built-in coding tools (read, write, edit, search, run
        /// process, task plan), sent with every model turn. A Runtimes test keeps it within a quarter of the measured value.
        /// </summary>
        public const int BuiltInToolSchemaTokens = 3000;

        /// <summary>
        /// Estimated schema tokens of one scoped Armada MCP tool, measured at 3.2 characters per token over the lists of a
        /// builder and a judge (E2E.ToolListBudgets keeps it true).
        /// </summary>
        public const int ArmadaToolSchemaTokens = 350;

        /// <summary>
        /// Tools every employee is shown: the stage's handoff artifact, the memory search, the mission's own status, the
        /// vessel model-context update the instructions ask for, the directory with its Agent Cards (AG-3.9),
        /// and the one-time wake with which it looks at something again later (AG-16.11).
        /// </summary>
        public static readonly IReadOnlyList<string> CommonTools = new List<string>
        {
            "get_handoff_artifact",
            "search_memory",
            "mission_status",
            "update_vessel_context",
            "find_employees",
            "get_agent_card",
            "consult_employee",
            "get_consult",
            "send_message",
            "escalate",
            "file_finding",
            "dispose_finding",
            "verify_finding",
            OneTimeWakeService.ScheduleTool,
            OneTimeWakeService.CancelTool
        };

        /// <summary>
        /// Tools every run may call for its own mission and lineage (AG-6.9), shown up front to one without a repository.
        /// </summary>
        public static readonly IReadOnlyList<string> ArtifactTools = new List<string>
        {
            "put_artifact",
            "get_artifact"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// The Armada MCP tools a duty is shown up front (<see cref="DutyDefinition.ToolScope"/>): <see cref="CommonTools"/>,
        /// the duty's own, and its submit tool. General has the common tools only.
        /// </summary>
        /// <param name="duty">Duty of the mission.</param>
        /// <returns>Distinct tool names in a stable order.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the duty has no row.</exception>
        public static List<string> ForDuty(DutyEnum duty)
        {
            return new List<string>(DutyCatalog.For(duty).ToolScope);
        }

        /// <summary>
        /// The tools a mission is shown up front: its duty's, and the artifact tools when it works without a repository,
        /// because an artifact is then how it hands over a file (AG-6.9).
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>Distinct tool names in a stable order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="mission"/> is null.</exception>
        public static List<string> ForMission(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            List<string> tools = ForDuty(DutyResolver.OfOrBuild(mission));
            if (mission.WorkspaceKind != WorkspaceKindEnum.Dock) tools.AddRange(ArtifactTools);
            return tools;
        }

        /// <summary>
        /// Estimated tool schema tokens a mission launch sends with every model turn, for the instructions budget: the
        /// built-in coding tools when the captain has tools, plus the duty's scoped Armada tools and the discovery tool
        /// when it has the Armada MCP tools. CLI runtimes load their own tool schemas and count as zero.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <param name="builtInTools">Whether the launch sends the built-in coding tools.</param>
        /// <param name="mcpTools">Whether the launch sends the scoped Armada MCP tools.</param>
        /// <returns>Estimated tokens.</returns>
        public static long EstimateSchemaTokens(DutyEnum duty, bool builtInTools, bool mcpTools)
        {
            long tokens = builtInTools ? BuiltInToolSchemaTokens : 0;
            if (builtInTools && mcpTools) tokens += (long)(ForDuty(duty).Count + 1) * ArmadaToolSchemaTokens;
            return tokens;
        }

        /// <summary>
        /// Format a scope for <see cref="EnvironmentVariable"/>.
        /// </summary>
        /// <param name="tools">Tool names.</param>
        /// <returns>Comma-separated names.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="tools"/> is null.</exception>
        public static string Format(IEnumerable<string> tools)
        {
            if (tools == null) throw new ArgumentNullException(nameof(tools));
            return String.Join(",", tools.Where(t => !String.IsNullOrWhiteSpace(t)).Select(t => t.Trim()));
        }

        /// <summary>
        /// Parse the value of <see cref="EnvironmentVariable"/>. Null or blank means no scope (the runtime keeps its own
        /// exposure rules).
        /// </summary>
        /// <param name="value">Comma-separated tool names, or null.</param>
        /// <returns>Distinct tool names, or null when there is no scope.</returns>
        public static HashSet<string>? Parse(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            HashSet<string> tools = new HashSet<string>(
                value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                StringComparer.Ordinal);
            return tools.Count == 0 ? null : tools;
        }

        #endregion
    }
}
