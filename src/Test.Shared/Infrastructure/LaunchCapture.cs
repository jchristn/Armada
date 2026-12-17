namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Replaces every built-in runtime with one that records what it was handed at StartAsync (arguments, environment and
    /// the options set on the runtime beforehand) and starts nothing. Each stand-in derives from the real runtime, so code
    /// that configures a runtime by its type behaves as it does in a real launch.
    /// </summary>
    public sealed class LaunchCapture
    {
        #region Public-Members

        /// <summary>What the last launch was handed, one "name: value" per line, unset values left out.</summary>
        public string Last { get; private set; } = String.Empty;

        /// <summary>The prompt of the last launch.</summary>
        public string Prompt { get; private set; } = String.Empty;

        /// <summary>The environment of the last launch; empty when it was handed none.</summary>
        public Dictionary<string, string> Environment { get; private set; } = new Dictionary<string, string>();

        /// <summary>The MCP session token set on the last launch's runtime, or null.</summary>
        public string? McpSessionToken { get; private set; } = null;

        /// <summary>Number of launches recorded.</summary>
        public int Count { get; private set; } = 0;

        #endregion

        #region Private-Members

        // Above every real process id, so nothing the Admiral does with it reaches a real process.
        private static int _NextProcessId = 2100000000;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Replace the factory's built-in runtimes.
        /// </summary>
        /// <param name="factory">The factory.</param>
        /// <param name="logging">Logging module.</param>
        public void ReplaceRuntimes(AgentRuntimeFactory factory, LoggingModule logging)
        {
            factory.Override(AgentRuntimeEnum.ClaudeCode, () => new CapturingClaudeCodeRuntime(this, logging));
            factory.Override(AgentRuntimeEnum.Codex, () => new CapturingCodexRuntime(this, logging));
            factory.Override(AgentRuntimeEnum.Gemini, () => new CapturingGeminiRuntime(this, logging));
            factory.Override(AgentRuntimeEnum.Cursor, () => new CapturingCursorRuntime(this, logging));
            factory.Override(AgentRuntimeEnum.Mux, () => new CapturingMuxRuntime(this, logging));
            factory.Override(AgentRuntimeEnum.OpenCode, () => new CapturingOpenCodeRuntime(this, logging));
            factory.Override(AgentRuntimeEnum.Pi, () => new CapturingPiRuntime(this, logging));
            factory.Override(AgentRuntimeEnum.Antigravity, () => new CapturingAntigravityRuntime(this, logging));
            factory.Override(AgentRuntimeEnum.ApiEndpoint, () => new CapturingApiAgentRuntime(this, logging));
        }

        #endregion

        #region Private-Methods

        private Task<int> RecordAsync(IAgentRuntime runtime, string workingDirectory, string prompt, Dictionary<string, string>? environment,
            string? logFilePath, string? finalMessageFilePath, string? model, Captain? captain, bool isolateLaunch, int mcpPort, bool showThinking)
        {
            Count++;
            Prompt = prompt;
            Environment = environment == null ? new Dictionary<string, string>() : new Dictionary<string, string>(environment);
            McpSessionToken = (runtime as BaseAgentRuntime)?.McpSessionToken;

            StringBuilder text = new StringBuilder();
            Line(text, "workingDirectory", workingDirectory);
            Line(text, "model", model);
            Line(text, "captain", captain?.Id);
            Line(text, "captain.options", captain?.RuntimeOptionsJson);
            Line(text, "isolateLaunch", isolateLaunch);
            Line(text, "mcpPort", mcpPort);
            Line(text, "showThinking", showThinking);
            Line(text, "log", logFilePath);
            Line(text, "finalMessage", finalMessageFilePath);
            foreach (KeyValuePair<string, string> pair in Environment.OrderBy(p => p.Key, StringComparer.Ordinal))
                Line(text, "env." + pair.Key, pair.Value);

            if (runtime is BaseAgentRuntime hosted)
            {
                Line(text, "structuredProgress", hosted.StructuredProgress);
                Line(text, "mcpHost", hosted.McpHost);
                Line(text, "mcpSessionToken", hosted.McpSessionToken);
                Line(text, "mcpTokenWithFullIsolation", hosted.McpTokenWithFullIsolation);
                Line(text, "mcpAllowWorkingDirectoryFiles", hosted.McpAllowWorkingDirectoryFiles);
                Line(text, "login", hosted.Login?.Id);
            }

            if (runtime is ClaudeCodeRuntime claude)
            {
                Line(text, "permissionPromptTool", claude.PermissionPromptTool);
                Line(text, "permissionPromptTimeout", claude.PermissionPromptTimeoutSeconds);
            }

            if (runtime is CodexRuntime codex) Line(text, "approvalMode", codex.ApprovalMode);
            if (runtime is ApiAgentRuntime api)
            {
                Line(text, "shellPolicy", api.ShellPolicy);
                Line(text, "permissionPrompt", api.PermissionPrompt != null);
            }

            Last = text.ToString();
            return Task.FromResult(Interlocked.Increment(ref _NextProcessId));
        }

        private static void Line(StringBuilder text, string name, object? value)
        {
            if (value == null) return;
            text.Append(name).Append(": ").Append(value).Append('\n');
        }

        #endregion

        #region Nested-Types

        private sealed class CapturingClaudeCodeRuntime : ClaudeCodeRuntime
        {
            private readonly LaunchCapture _Capture;

            public CapturingClaudeCodeRuntime(LaunchCapture capture, LoggingModule logging) : base(logging)
            {
                _Capture = capture;
            }

            public override Task<int> StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment = null, string? logFilePath = null,
                string? finalMessageFilePath = null, string? model = null, Captain? captain = null, bool isolateLaunch = false, int mcpPort = 0,
                bool showThinking = false, CancellationToken token = default)
            {
                return _Capture.RecordAsync(this, workingDirectory, prompt, environment, logFilePath, finalMessageFilePath, model, captain, isolateLaunch, mcpPort, showThinking);
            }
        }

        private sealed class CapturingCodexRuntime : CodexRuntime
        {
            private readonly LaunchCapture _Capture;

            public CapturingCodexRuntime(LaunchCapture capture, LoggingModule logging) : base(logging)
            {
                _Capture = capture;
            }

            public override Task<int> StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment = null, string? logFilePath = null,
                string? finalMessageFilePath = null, string? model = null, Captain? captain = null, bool isolateLaunch = false, int mcpPort = 0,
                bool showThinking = false, CancellationToken token = default)
            {
                return _Capture.RecordAsync(this, workingDirectory, prompt, environment, logFilePath, finalMessageFilePath, model, captain, isolateLaunch, mcpPort, showThinking);
            }
        }

        private sealed class CapturingGeminiRuntime : GeminiRuntime
        {
            private readonly LaunchCapture _Capture;

            public CapturingGeminiRuntime(LaunchCapture capture, LoggingModule logging) : base(logging)
            {
                _Capture = capture;
            }

            public override Task<int> StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment = null, string? logFilePath = null,
                string? finalMessageFilePath = null, string? model = null, Captain? captain = null, bool isolateLaunch = false, int mcpPort = 0,
                bool showThinking = false, CancellationToken token = default)
            {
                return _Capture.RecordAsync(this, workingDirectory, prompt, environment, logFilePath, finalMessageFilePath, model, captain, isolateLaunch, mcpPort, showThinking);
            }
        }

        private sealed class CapturingCursorRuntime : CursorRuntime
        {
            private readonly LaunchCapture _Capture;

            public CapturingCursorRuntime(LaunchCapture capture, LoggingModule logging) : base(logging)
            {
                _Capture = capture;
            }

            public override Task<int> StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment = null, string? logFilePath = null,
                string? finalMessageFilePath = null, string? model = null, Captain? captain = null, bool isolateLaunch = false, int mcpPort = 0,
                bool showThinking = false, CancellationToken token = default)
            {
                return _Capture.RecordAsync(this, workingDirectory, prompt, environment, logFilePath, finalMessageFilePath, model, captain, isolateLaunch, mcpPort, showThinking);
            }
        }

        private sealed class CapturingMuxRuntime : MuxRuntime
        {
            private readonly LaunchCapture _Capture;

            public CapturingMuxRuntime(LaunchCapture capture, LoggingModule logging) : base(logging)
            {
                _Capture = capture;
            }

            public override Task<int> StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment = null, string? logFilePath = null,
                string? finalMessageFilePath = null, string? model = null, Captain? captain = null, bool isolateLaunch = false, int mcpPort = 0,
                bool showThinking = false, CancellationToken token = default)
            {
                return _Capture.RecordAsync(this, workingDirectory, prompt, environment, logFilePath, finalMessageFilePath, model, captain, isolateLaunch, mcpPort, showThinking);
            }
        }

        private sealed class CapturingOpenCodeRuntime : OpenCodeRuntime
        {
            private readonly LaunchCapture _Capture;

            public CapturingOpenCodeRuntime(LaunchCapture capture, LoggingModule logging) : base(logging)
            {
                _Capture = capture;
            }

            public override Task<int> StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment = null, string? logFilePath = null,
                string? finalMessageFilePath = null, string? model = null, Captain? captain = null, bool isolateLaunch = false, int mcpPort = 0,
                bool showThinking = false, CancellationToken token = default)
            {
                return _Capture.RecordAsync(this, workingDirectory, prompt, environment, logFilePath, finalMessageFilePath, model, captain, isolateLaunch, mcpPort, showThinking);
            }
        }

        private sealed class CapturingPiRuntime : PiRuntime
        {
            private readonly LaunchCapture _Capture;

            public CapturingPiRuntime(LaunchCapture capture, LoggingModule logging) : base(logging)
            {
                _Capture = capture;
            }

            public override Task<int> StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment = null, string? logFilePath = null,
                string? finalMessageFilePath = null, string? model = null, Captain? captain = null, bool isolateLaunch = false, int mcpPort = 0,
                bool showThinking = false, CancellationToken token = default)
            {
                return _Capture.RecordAsync(this, workingDirectory, prompt, environment, logFilePath, finalMessageFilePath, model, captain, isolateLaunch, mcpPort, showThinking);
            }
        }

        private sealed class CapturingAntigravityRuntime : AntigravityRuntime
        {
            private readonly LaunchCapture _Capture;

            public CapturingAntigravityRuntime(LaunchCapture capture, LoggingModule logging) : base(logging)
            {
                _Capture = capture;
            }

            public override Task<int> StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment = null, string? logFilePath = null,
                string? finalMessageFilePath = null, string? model = null, Captain? captain = null, bool isolateLaunch = false, int mcpPort = 0,
                bool showThinking = false, CancellationToken token = default)
            {
                return _Capture.RecordAsync(this, workingDirectory, prompt, environment, logFilePath, finalMessageFilePath, model, captain, isolateLaunch, mcpPort, showThinking);
            }
        }

        private sealed class CapturingApiAgentRuntime : ApiAgentRuntime, IAgentRuntime
        {
            private readonly LaunchCapture _Capture;

            public CapturingApiAgentRuntime(LaunchCapture capture, LoggingModule logging) : base(id => null, logging)
            {
                _Capture = capture;
            }

            Task<int> IAgentRuntime.StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment, string? logFilePath,
                string? finalMessageFilePath, string? model, Captain? captain, bool isolateLaunch, int mcpPort, bool showThinking, CancellationToken token)
            {
                return _Capture.RecordAsync(this, workingDirectory, prompt, environment, logFilePath, finalMessageFilePath, model, captain, isolateLaunch, mcpPort, showThinking);
            }
        }

        #endregion
    }
}
