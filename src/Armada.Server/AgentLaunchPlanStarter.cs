namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using Armada.Runtimes.Logins;

    /// <summary>
    /// Starts a process from an <see cref="AgentLaunchPlan"/>. Everything a runtime is told comes from the plan, so a local
    /// runtime and the <see cref="HarborLaunchRequest"/> a <see cref="RemoteAgentRuntime"/> sends say the same thing.
    /// Thread safe (stateless).
    /// </summary>
    internal static class AgentLaunchPlanStarter
    {
        #region Internal-Methods

        /// <summary>
        /// Configure the runtime as the plan says and start it.
        /// </summary>
        /// <param name="runtime">The runtime the plan was made for.</param>
        /// <param name="plan">The plan.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Process id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when runtime or plan is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the plan has no working directory.</exception>
        /// <exception cref="Armada.Core.Services.RuntimeLoginUnavailableException">Thrown when the login is for another runtime
        /// or host.</exception>
        internal static async Task<int> StartAsync(IAgentRuntime runtime, AgentLaunchPlan plan, CancellationToken token = default)
        {
            if (runtime == null) throw new ArgumentNullException(nameof(runtime));
            if (plan == null) throw new ArgumentNullException(nameof(plan));

            CliPermissionLaunch.Apply(runtime, plan.Permission.Policy, plan.Permission.PromptTimeoutSeconds, plan.Permission.InProcessPrompt);
            if (plan.ReadOnly) RequireReadOnly(runtime);
            if (plan.AskEveryTool) RequireAskEveryTool(runtime);
            if (runtime is BaseAgentRuntime hosted) Configure(hosted, plan);
            else if (runtime is RemoteAgentRuntime remote) Configure(remote, plan);

            RuntimeLoginBinding.Bind(runtime, plan.Captain, plan.Login);
            return await runtime.StartAsync(
                plan.WorkingDirectory ?? throw new InvalidOperationException("Dock worktree path is null"),
                plan.Instructions,
                plan.Environment.ToDictionary(),
                logFilePath: plan.LogFilePath,
                finalMessageFilePath: plan.FinalMessageFilePath,
                model: plan.Model,
                captain: plan.Captain,
                isolateLaunch: true,
                mcpPort: plan.Mcp.Port,
                token: token).ConfigureAwait(false);
        }

        #endregion

        #region Internal-Methods

        // A shadow run and a consult never start on a harness that cannot hold itself to reading.
        internal static void RequireReadOnly(IAgentRuntime runtime)
        {
            if (runtime is RemoteAgentRuntime remote)
            {
                remote.ReadOnly = true;
                return;
            }

            if (runtime is BaseAgentRuntime local && local.SupportsReadOnly)
            {
                local.ReadOnly = true;
                return;
            }

            throw new NotSupportedException(runtime.Name + " has no read-only mode, so it cannot run a shadow run or answer a consult.");
        }

        #endregion

        #region Private-Methods

        // A Publish stage never starts on a harness whose own settings could let a command run unasked.
        private static void RequireAskEveryTool(IAgentRuntime runtime)
        {
            if (runtime is ApiAgentRuntime api) api.AskEveryTool = true;
            else if (runtime is BaseAgentRuntime local && local.SupportsAskEveryTool) local.AskEveryTool = true;
            // The Harbor holds its own harness to it, and refuses the launch when it cannot.
            else if (runtime is RemoteAgentRuntime remote) remote.AskEveryTool = true;
            else throw new NotSupportedException(runtime.Name + " cannot be made to ask Armada about every tool, so it cannot run a Publish stage.");
        }

        private static void Configure(BaseAgentRuntime runtime, AgentLaunchPlan plan)
        {
            // Stream the captain's structured output (Claude Code, Codex) so its activity is visible while it runs; the
            // runtime decodes it into the readable output text mode prints, so the final message is unchanged.
            runtime.StructuredProgress = true;
            runtime.McpHost = plan.Mcp.Host;
            runtime.McpSessionToken = plan.Mcp.SessionToken;
            runtime.ToolServers = plan.ToolServers;
        }

        private static void Configure(RemoteAgentRuntime runtime, AgentLaunchPlan plan)
        {
            // Tell the Harbor what it runs, for its job list and logs.
            runtime.JobKind = HarborJobKindEnum.Mission;
            runtime.MissionId = plan.MissionId;
            runtime.EmployeeId = plan.EmployeeId;
            runtime.RevisionId = plan.RevisionId;
            runtime.LineageId = plan.LineageId;
            runtime.ExecutiveId = plan.ExecutiveId;
            runtime.StructuredProgress = true;
            runtime.Display = plan.Display;
            runtime.ToolServers = plan.ToolServers;
            // The Harbor binds the token against the MCP URL it was given in the handshake.
            if (plan.Mcp.SessionToken != null) runtime.McpSessionToken = plan.Mcp.SessionToken;
        }

        #endregion
    }
}
