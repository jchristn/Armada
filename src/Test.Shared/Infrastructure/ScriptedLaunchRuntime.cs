namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Runtimes;
    using SyslogLogging;

    /// <summary>
    /// Claude Code stand-in whose launch fails before a process starts, or whose process has already ended when the launch
    /// returns, or runs until it is stopped. It starts nothing; its process id is synthetic.
    /// </summary>
    internal sealed class ScriptedLaunchRuntime : ClaudeCodeRuntime
    {
        /// <summary>The process id of a launch that does not fail, above every real one.</summary>
        internal const int ProcessId = 2_090_000_001;

        /// <summary>The process does not end by itself.</summary>
        internal bool KeepsRunning { get; init; } = false;

        /// <summary>The processes that were stopped.</summary>
        internal List<int> Stopped { get; } = new List<int>();

        private readonly Exception? _Failure;
        private readonly Action<string?> _Launched;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="launched">Receives the run token the launch was handed.</param>
        /// <param name="failure">What the launch throws, or null for a process that ends at once.</param>
        internal ScriptedLaunchRuntime(LoggingModule logging, Action<string?> launched, Exception? failure) : base(logging)
        {
            _Launched = launched ?? throw new ArgumentNullException(nameof(launched));
            _Failure = failure;
        }

        /// <inheritdoc />
        public override Task<int> StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment = null, string? logFilePath = null,
            string? finalMessageFilePath = null, string? model = null, Captain? captain = null, bool isolateLaunch = true, int mcpPort = 0,
            bool showThinking = false, CancellationToken token = default)
        {
            _Launched(McpSessionToken);
            if (_Failure != null) throw _Failure;
            RaiseProcessStarted(ProcessId);
            if (!KeepsRunning) RaiseProcessExited(ProcessId, 0);
            return Task.FromResult(ProcessId);
        }

        /// <inheritdoc />
        public override Task StopAsync(int processId, CancellationToken token = default)
        {
            Stopped.Add(processId);
            RaiseProcessExited(processId, 143);
            return Task.CompletedTask;
        }
    }
}
