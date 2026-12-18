namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes;
    using Armada.Runtimes.Logins;
    using SyslogLogging;

    /// <summary>
    /// Shared helpers for runtime login tests: a scratch root, CLI runtimes pointed at the <see cref="EnvironmentEchoHarness"/>,
    /// and a launch that returns what the harness received. Every directory lives under the system temp folder; nothing
    /// touches a real login.
    /// </summary>
    public static class RuntimeLoginTestKit
    {
        /// <summary>
        /// The CLI runtimes that can run as a runtime login.
        /// </summary>
        public static IReadOnlyList<AgentRuntimeEnum> LoginRuntimes { get; } = new List<AgentRuntimeEnum>
        {
            AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Cursor,
            AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi, AgentRuntimeEnum.Mux
        };

        /// <summary>
        /// Create a fresh scratch directory under the system temp folder.
        /// </summary>
        /// <param name="prefix">Name prefix.</param>
        /// <returns>The directory.</returns>
        public static string NewRoot(string prefix)
        {
            string root = Path.Combine(Path.GetTempPath(), prefix + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            return root;
        }

        /// <summary>
        /// A planner on a fresh platform of this OS whose home directory is a scratch root, so login directories under the root
        /// may be created (a missing directory outside the home and managed root is refused, ML-13.7).
        /// </summary>
        /// <param name="root">The scratch root.</param>
        /// <returns>The planner.</returns>
        public static RuntimeLoginEnvironmentPlanner PlannerUnder(string root)
        {
            RuntimeLoginPlatformBase platform = (RuntimeLoginPlatformBase)RuntimeLoginPlatforms.For(RuntimeLoginPlatforms.CurrentPlatform());
            platform.HomeDirectory = root;
            return new RuntimeLoginEnvironmentPlanner(null, platform);
        }

        /// <summary>
        /// Delete a scratch directory, ignoring failures.
        /// </summary>
        /// <param name="root">The directory.</param>
        public static void DeleteRoot(string root)
        {
            try { if (Directory.Exists(root)) Directory.Delete(root, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>
        /// A logging module that writes nowhere.
        /// </summary>
        /// <returns>The module.</returns>
        public static LoggingModule QuietLogging()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        /// <summary>
        /// A CLI runtime whose executable is the given path.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="executable">Executable path.</param>
        /// <returns>The runtime.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The runtime is not a login runtime.</exception>
        public static BaseAgentRuntime CreateRuntime(AgentRuntimeEnum runtime, LoggingModule logging, string executable)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode: return new ClaudeCodeRuntime(logging) { ExecutablePath = executable };
                case AgentRuntimeEnum.Codex: return new CodexRuntime(logging) { ExecutablePath = executable };
                case AgentRuntimeEnum.Gemini: return new GeminiRuntime(logging) { ExecutablePath = executable };
                case AgentRuntimeEnum.Cursor: return new CursorRuntime(logging) { ExecutablePath = executable };
                case AgentRuntimeEnum.OpenCode: return new OpenCodeRuntime(logging) { ExecutablePath = executable };
                case AgentRuntimeEnum.Pi: return new PiRuntime(logging) { ExecutablePath = executable };
                case AgentRuntimeEnum.Mux: return new MuxRuntime(logging) { ExecutablePath = executable };
                case AgentRuntimeEnum.Antigravity: return new AntigravityRuntime(logging) { ExecutablePath = executable, HostProfileDirectory = Path.Combine(Path.GetDirectoryName(executable) ?? Path.GetTempPath(), "no-profile") };
                default: throw new ArgumentOutOfRangeException(nameof(runtime));
            }
        }

        /// <summary>
        /// Launch a runtime as a login against the echo harness and return what the harness received.
        /// </summary>
        /// <param name="root">Scratch root.</param>
        /// <param name="runtime">Runtime.</param>
        /// <param name="login">Login, or null for none.</param>
        /// <param name="planner">Planner.</param>
        /// <param name="leases">Leases.</param>
        /// <param name="environment">Caller environment, or null.</param>
        /// <param name="isolate">Whether to request full launch isolation.</param>
        /// <param name="logFile">Mission log file, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record.</returns>
        public static async Task<EnvironmentEchoRecord> LaunchAsync(
            string root,
            AgentRuntimeEnum runtime,
            RuntimeLogin? login,
            RuntimeLoginEnvironmentPlanner planner,
            RuntimeLoginLeases leases,
            Dictionary<string, string>? environment = null,
            bool isolate = false,
            string? logFile = null,
            CancellationToken token = default)
        {
            string id = Guid.NewGuid().ToString("N");
            string record = Path.Combine(root, "record-" + id + ".txt");
            string harness = EnvironmentEchoHarness.Write(Path.Combine(root, "bin-" + id), runtime.ToString().ToLowerInvariant(), record);
            string work = Path.Combine(root, "work-" + id);
            Directory.CreateDirectory(work);

            BaseAgentRuntime instance = CreateRuntime(runtime, QuietLogging(), harness);
            instance.LoginPlanner = planner;
            instance.LoginLeases = leases;
            RuntimeLoginBinding.Bind(instance, null, login);

            TaskCompletionSource<bool> exited = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            instance.OnProcessExited += (int pid, int? code) => exited.TrySetResult(true);
            await instance.StartAsync(work, "say hi", environment, logFilePath: logFile, isolateLaunch: isolate, mcpPort: isolate ? 7891 : 0, token: token).ConfigureAwait(false);
            Task finished = await Task.WhenAny(exited.Task, Task.Delay(30000, token)).ConfigureAwait(false);
            if (finished != exited.Task) throw new TimeoutException("the echo harness for " + runtime + " did not exit");

            // The lease is released just after the exit is reported.
            if (login != null)
            {
                for (int i = 0; i < 100 && leases.SharedCount(login.Id) > 0; i++) await Task.Delay(20, token).ConfigureAwait(false);
            }

            return await EnvironmentEchoHarness.ReadAsync(record, token).ConfigureAwait(false);
        }

        /// <summary>
        /// A login of a runtime and mode with a fresh directory under the root (created unless told otherwise).
        /// </summary>
        /// <param name="root">Scratch root.</param>
        /// <param name="runtime">Runtime.</param>
        /// <param name="mode">Mode.</param>
        /// <param name="create">Whether to create the directory.</param>
        /// <returns>The login.</returns>
        public static RuntimeLogin NewLogin(string root, AgentRuntimeEnum runtime, RuntimeLoginModeEnum mode, bool create = true)
        {
            string directory = Path.Combine(root, "logins", runtime.ToString().ToLowerInvariant() + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            if (create) Directory.CreateDirectory(directory);
            return new RuntimeLogin
            {
                Name = "personal@example.com",
                Runtime = runtime,
                Mode = mode,
                ConfigDirectory = mode == RuntimeLoginModeEnum.HostDefault ? null : directory
            };
        }
    }
}
