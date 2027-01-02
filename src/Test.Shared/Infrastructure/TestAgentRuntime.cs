namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Runtimes;
    using SyslogLogging;

    /// <summary>
    /// Minimal concrete implementation for testing <see cref="BaseAgentRuntime"/>. Uses a simple
    /// cross-platform command (<c>dotnet --version</c>) by default, with overridable command and
    /// argument list so suites can exercise valid launches, invalid commands, and output streaming.
    /// </summary>
    public class TestAgentRuntime : BaseAgentRuntime
    {
        /// <summary>
        /// Runtime name.
        /// </summary>
        public override string Name => "TestRuntime";

        /// <summary>
        /// Whether the runtime supports resuming a prior session.
        /// </summary>
        public override bool SupportsResume => false;

        /// <summary>
        /// Command to launch; overridable to test invalid-command handling.
        /// </summary>
        public string CommandOverride { get; set; } = "dotnet";

        /// <summary>
        /// Argument list passed to the launched command.
        /// </summary>
        public List<string> ArgsOverride { get; set; } = new List<string> { "--version" };

        /// <summary>
        /// When true, the prompt is delivered on the launched command's stdin (as the Claude Code, Codex, Gemini,
        /// Cursor, and OpenCode runtimes do) instead of being dropped.
        /// </summary>
        public bool PromptOnStdin { get; set; } = false;

        /// <summary>
        /// Stands in for the forced kill, so a suite can have an agent that outlives it. Null kills for real.
        /// </summary>
        public Action<Process>? KillOverride { get; set; } = null;

        /// <summary>
        /// Initialize the test runtime.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        public TestAgentRuntime(LoggingModule logging) : base(logging)
        {
        }

        /// <summary>
        /// Launch a process that ignores the request to exit, and wait until it does.
        /// </summary>
        /// <returns>Its process id. The caller kills it.</returns>
        public async Task<int> StartStubbornAsync()
        {
            if (OperatingSystem.IsWindows())
            {
                CommandOverride = "powershell";
                ArgsOverride = new List<string> { "-NoProfile", "-Command", "'ready'; Start-Sleep 120" };
            }
            else
            {
                CommandOverride = "sh";
                ArgsOverride = new List<string> { "-c", "trap '' TERM; echo ready; sleep 120; true" };
            }

            TaskCompletionSource ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            OnOutputReceived += (_, line) => { if (line.Contains("ready", StringComparison.Ordinal)) ready.TrySetResult(); };
            int processId = await StartAsync(System.IO.Path.GetTempPath(), "stay").ConfigureAwait(false);
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
            return processId;
        }

        /// <inheritdoc />
        internal override void ForceKill(Process process)
        {
            if (KillOverride != null) KillOverride(process);
            else base.ForceKill(process);
        }

        /// <summary>
        /// Resolve the launch command.
        /// </summary>
        /// <returns>The command.</returns>
        protected override Armada.Core.Enums.AgentRuntimeEnum RuntimeType => Armada.Core.Enums.AgentRuntimeEnum.ClaudeCode;

        protected override string GetCommand() => CommandOverride;

        /// <summary>
        /// Build the argument list for the launched command.
        /// </summary>
        /// <param name="workingDirectory">Working directory.</param>
        /// <param name="prompt">Prompt text.</param>
        /// <param name="model">Optional model.</param>
        /// <param name="finalMessageFilePath">Optional final message artifact path.</param>
        /// <param name="captain">Optional captain.</param>
        /// <returns>The argument list.</returns>
        protected override List<string> BuildArguments(
            string workingDirectory,
            string prompt,
            string? model,
            string? finalMessageFilePath,
            Captain? captain) => ArgsOverride;

        /// <summary>
        /// Whether the prompt is written to the launched command's stdin; see <see cref="PromptOnStdin"/>.
        /// </summary>
        protected override bool UsePromptStdin => PromptOnStdin;

        /// <summary>
        /// The stand-in command (for example <c>sleep</c>) takes no agent CLI flags, so the launch plan's MCP binding
        /// arguments (mission-scoped or isolated launches) are not appended; the planners are covered by their own suites.
        /// </summary>
        /// <param name="args">The runtime's arguments.</param>
        /// <param name="extraArguments">The plan's extra arguments (ignored).</param>
        protected override void AppendLaunchArguments(List<string> args, List<string> extraArguments)
        {
        }
    }
}
