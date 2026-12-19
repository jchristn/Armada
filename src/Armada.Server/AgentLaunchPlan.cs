namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using Armada.Core.Harbor;
    using Armada.Core.Models;

    /// <summary>
    /// What a captain's process is handed, and why. Built once by <see cref="AgentLaunchPlanner"/> and put on the runtime by
    /// <see cref="AgentLaunchPlanStarter"/>, on the Admiral host and through a Harbor alike. Each kind of thing has one
    /// place: a variable in <see cref="Environment"/>, a tool server or its token in <see cref="Mcp"/>, what the process may
    /// do in <see cref="Permission"/>, whose account it uses in <see cref="Login"/>, and which work it belongs to in
    /// <see cref="MissionId"/> and its neighbors.
    /// </summary>
    internal sealed class AgentLaunchPlan
    {
        #region Public-Members

        /// <summary>Mission the process runs.</summary>
        public required string MissionId { get; init; }

        /// <summary>Employee (emp_) the process runs as, or null when the mission names none.</summary>
        public string? EmployeeId { get; init; } = null;

        /// <summary>Revision (erv_) of that employee, or null.</summary>
        public string? RevisionId { get; init; } = null;

        /// <summary>
        /// The lineage the mission belongs to, or null.
        /// </summary>
        public string? LineageId { get; init; } = null;

        /// <summary>
        /// The executive whose organization the mission works for, or null. Read for a Harbor launch only.
        /// </summary>
        public string? ExecutiveId { get; init; } = null;

        /// <summary>
        /// Captain as launched: its auto-approve option reflects <see cref="Permission"/> rather than what is stored. The
        /// runtime reads its other options, and the endpoint of an API endpoint captain, from here.
        /// </summary>
        public required Captain Captain { get; init; }

        /// <summary>Harbor the process runs on, or null for the Admiral host.</summary>
        public string? HarborId { get; init; } = null;

        /// <summary>Directory the process works in: the dock's worktree. Null for a dock without one, which cannot start.</summary>
        public string? WorkingDirectory { get; init; } = null;

        /// <summary>Model to run, or null for the runtime's default.</summary>
        public string? Model { get; init; } = null;

        /// <summary>The prompt. The runtime decides how it is delivered (argument or stdin).</summary>
        public required string Instructions { get; init; }

        /// <summary>Variables added to the process's environment: the stage contract, tool scope, timeouts and tokens.</summary>
        public AgentLaunchEnvironment Environment { get; init; } = new AgentLaunchEnvironment();

        /// <summary>MCP servers the process is connected to.</summary>
        public required AgentLaunchMcp Mcp { get; init; }

        /// <summary>What the process may do without asking.</summary>
        public required AgentLaunchPermission Permission { get; init; }

        /// <summary>Runtime login the process runs as, or null for the host's default login. Credentials stay on its host.</summary>
        public RuntimeLogin? Login { get; init; } = null;

        /// <summary>Mission log the Admiral keeps.</summary>
        public required string LogFilePath { get; init; }

        /// <summary>Where the final message is written, for handoffs.</summary>
        public required string FinalMessageFilePath { get; init; }

        /// <summary>What a Harbor shows for the job; null on the Admiral host.</summary>
        public HarborLaunchDisplay? Display { get; init; } = null;

        /// <summary>
        /// Whether every tool call is put to Armada first (a Publish stage, AG-8.12).
        /// </summary>
        public bool AskEveryTool { get; init; } = false;

        /// <summary>Whether the harness runs in its own read-only mode: a shadow run (AG-3.7).</summary>
        public bool ReadOnly { get; init; } = false;

        /// <summary>Tool servers granted to the employee that this run gets (AG-6.10).</summary>
        public List<ToolServerLaunchEntry> ToolServers { get; init; } = new List<ToolServerLaunchEntry>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The plan in one line. Environment values and the MCP token are redacted, and the instructions and the captain's
        /// runtime options are left out.
        /// </summary>
        /// <returns>Text safe to log.</returns>
        public override string ToString()
        {
            StringBuilder text = new StringBuilder();
            text.Append("mission ").Append(MissionId);
            text.Append(" as ").Append(Captain.Runtime).Append(" captain ").Append(Captain.Id);
            text.Append(" on ").Append(HarborId == null ? "the Admiral host" : "Harbor " + HarborId);
            text.Append("; directory ").Append(WorkingDirectory ?? "none");
            text.Append("; model ").Append(String.IsNullOrEmpty(Model) ? "default" : Model);
            text.Append("; login ").Append(Login == null ? "host default" : Login.Id + " (" + Login.Mode + ")");
            text.Append("; permission ").Append(Permission);
            text.Append("; MCP ").Append(Mcp);
            text.Append("; environment ").Append(Environment);
            text.Append("; instructions ").Append(Instructions.Length).Append(" characters");
            return text.ToString();
        }

        #endregion
    }
}
