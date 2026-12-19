namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using Armada.Core.Enums;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using Armada.Server;
    using SyslogLogging;

    /// <summary>
    /// A stub agent runtime for end-to-end dispatch tests: every launch starts a small, long-running OS process the test
    /// owns (<c>sleep</c> on Linux and macOS, <c>ping</c> on Windows) instead of a real agent CLI. Dispatch then behaves
    /// the same on every machine: the launch succeeds whether or not Claude Code or Codex is installed, no model is
    /// called, and the mission stays InProgress until the process is stopped. Register it with
    /// <see cref="InstallOn"/> (the in-process test servers do this for every CLI runtime) and call <see cref="StopAll"/>
    /// when the server or case ends.
    /// </summary>
    public sealed class StubAgentProcesses
    {
        #region Public-Members

        /// <summary>
        /// Runtimes that launch a locally installed agent CLI. ApiEndpoint calls a configured HTTP endpoint and Custom
        /// runtimes are registered by name, so neither depends on what the host has installed.
        /// </summary>
        public static IReadOnlyList<AgentRuntimeEnum> CliRuntimes { get; } = new List<AgentRuntimeEnum>
        {
            AgentRuntimeEnum.ClaudeCode,
            AgentRuntimeEnum.Codex,
            AgentRuntimeEnum.Gemini,
            AgentRuntimeEnum.Cursor,
            AgentRuntimeEnum.Mux,
            AgentRuntimeEnum.OpenCode,
            AgentRuntimeEnum.Pi
        };

        /// <summary>
        /// Process ids of every stub agent started so far.
        /// </summary>
        public IReadOnlyList<int> StartedProcessIds
        {
            get { lock (_Lock) { return new List<int>(_StartedProcessIds); } }
        }

        #endregion

        #region Private-Members

        private readonly LoggingModule _Logging;
        private readonly object _Lock = new object();
        private readonly List<int> _StartedProcessIds = new List<int>();
        private const int _LifetimeSeconds = 600;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module for the runtimes it creates.</param>
        public StubAgentProcesses(LoggingModule logging)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Make every CLI runtime of a server launch stub processes from this instance. Call it before the server starts: a
        /// started server dispatches waiting work at once, and would launch the real CLI.
        /// </summary>
        /// <param name="server">A server that has not started.</param>
        /// <param name="previous">Runtimes of the server this one replaces, whose scripts it keeps, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="server"/> is null.</exception>
        public void InstallOn(ArmadaServer server, AgentRuntimeFactory? previous = null)
        {
            if (server == null) throw new ArgumentNullException(nameof(server));
            server.Components.RuntimesCreated = factory =>
            {
                foreach (AgentRuntimeEnum runtime in CliRuntimes)
                    factory.Override(runtime, previous == null ? CreateRuntime : () => previous.Create(runtime));
            };
        }

        /// <summary>
        /// Create one runtime instance (the factory passed to <see cref="AgentRuntimeFactory.Override"/>).
        /// </summary>
        /// <returns>A runtime whose launches start a long-running stub process.</returns>
        public IAgentRuntime CreateRuntime()
        {
            TestAgentRuntime runtime = new TestAgentRuntime(_Logging);
            if (OperatingSystem.IsWindows())
            {
                runtime.CommandOverride = "ping";
                runtime.ArgsOverride = new List<string> { "-n", (_LifetimeSeconds + 1).ToString(), "127.0.0.1" };
            }
            else
            {
                runtime.CommandOverride = "sleep";
                runtime.ArgsOverride = new List<string> { _LifetimeSeconds.ToString() };
            }

            runtime.OnProcessStarted += (int processId) =>
            {
                lock (_Lock) { _StartedProcessIds.Add(processId); }
            };
            return runtime;
        }

        /// <summary>
        /// Write a recording stub <c>pi</c> executable (POSIX shell) into <paramref name="directory"/>. Each run records
        /// its argv (one argument per line) in <c>pi-argv.txt</c>, its stdin in <c>pi-stdin.txt</c>, its working
        /// directory in <c>pi-cwd.txt</c>, the inherited <c>ARMADA_MCP_TOKEN</c> in <c>pi-token.txt</c>, and copies of the
        /// working directory's <c>.pi/mcp.json</c> and <c>AGENTS.override.md</c> (when present) as <c>pi-mcp.json</c> and
        /// <c>pi-agents-override.md</c>, the inherited <c>ARMADA_MCP_URL</c> and <c>ARMADA_PERMISSION_TIMEOUT_SECONDS</c> in
        /// <c>pi-mcp-url.txt</c> and <c>pi-permission-timeout.txt</c>, and the contents of an <c>@file</c> argument in
        /// <c>pi-prompt-file.txt</c>. It then replays <c>pi-replay.jsonl</c> to stdout (when present), optionally
        /// sleeping for the seconds in <c>pi-sleep.txt</c>, and exits with the code in <c>pi-exit.txt</c> (default 0).
        /// </summary>
        /// <param name="directory">Directory that holds the stub and its record files.</param>
        /// <returns>Full path of the stub executable.</returns>
        public static string WritePiStub(string directory)
        {
            if (String.IsNullOrEmpty(directory)) throw new ArgumentNullException(nameof(directory));
            System.IO.Directory.CreateDirectory(directory);
            string stub = System.IO.Path.Combine(directory, "pi");
            string script =
                "#!/bin/sh\n"
                + "d='" + directory.Replace("'", "'\\''") + "'\n"
                + ": > \"$d/pi-argv.txt\"\n"
                + "for a in \"$@\"; do printf '%s\\n' \"$a\" >> \"$d/pi-argv.txt\"; done\n"
                + "cat > \"$d/pi-stdin.txt\"\n"
                + "pwd > \"$d/pi-cwd.txt\"\n"
                + "printf '%s' \"$ARMADA_MCP_TOKEN\" > \"$d/pi-token.txt\"\n"
                + "printf '%s' \"$ARMADA_MCP_URL\" > \"$d/pi-mcp-url.txt\"\n"
                + "printf '%s' \"$ARMADA_PERMISSION_TIMEOUT_SECONDS\" > \"$d/pi-permission-timeout.txt\"\n"
                + "for a in \"$@\"; do case \"$a\" in @*) cp \"${a#@}\" \"$d/pi-prompt-file.txt\";; esac; done\n"
                + "if [ -f .pi/mcp.json ]; then cp .pi/mcp.json \"$d/pi-mcp.json\"; fi\n"
                + "if [ -f AGENTS.override.md ]; then cp AGENTS.override.md \"$d/pi-agents-override.md\"; fi\n"
                + "if [ -f \"$d/pi-replay.jsonl\" ]; then cat \"$d/pi-replay.jsonl\"; fi\n"
                + "if [ -f \"$d/pi-sleep.txt\" ]; then sleep \"$(cat \"$d/pi-sleep.txt\")\"; fi\n"
                + "code=0; if [ -f \"$d/pi-exit.txt\" ]; then code=$(cat \"$d/pi-exit.txt\"); fi\n"
                + "exit $code\n";
            System.IO.File.WriteAllText(stub, script);
            if (!OperatingSystem.IsWindows())
                System.IO.File.SetUnixFileMode(stub, System.IO.UnixFileMode.UserRead | System.IO.UnixFileMode.UserWrite | System.IO.UnixFileMode.UserExecute);
            return stub;
        }

        /// <summary>
        /// True when the stub process with the given id is still running.
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <returns>True when running.</returns>
        public static bool IsRunning(int processId)
        {
            try
            {
                using (Process process = Process.GetProcessById(processId))
                {
                    return !process.HasExited;
                }
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        /// <summary>
        /// Kill every stub process this instance started that is still running (by process id).
        /// </summary>
        public void StopAll()
        {
            foreach (int processId in StartedProcessIds)
            {
                try
                {
                    using (Process process = Process.GetProcessById(processId))
                    {
                        if (!process.HasExited) process.Kill(entireProcessTree: true);
                    }
                }
                catch (ArgumentException)
                {
                }
                catch (InvalidOperationException)
                {
                }
            }
        }

        #endregion
    }
}
