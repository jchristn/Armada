namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Runtimes;
    using SyslogLogging;

    /// <summary>
    /// A scripted captain on a Harbor. The Harbor's job runner treats it as Claude Code, so the prompts, the secrets and the relay
    /// are set up as for the real harness, and no CLI starts.
    /// </summary>
    public sealed class HarborScriptedRuntime : ClaudeCodeRuntime
    {
        private static readonly ConcurrentDictionary<int, CancellationTokenSource> _Running = new ConcurrentDictionary<int, CancellationTokenSource>();
        private static int _Next = 2_050_000_000;
        private readonly StubCaptainBehavior _Behavior;
        private readonly Func<string, string> _NameOf;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging.</param>
        /// <param name="behavior">What the captains do.</param>
        /// <param name="nameOf">The captain that a working directory and a prompt are for. A Harbor is not told.</param>
        public HarborScriptedRuntime(LoggingModule logging, StubCaptainBehavior behavior, Func<string, string> nameOf) : base(logging)
        {
            _Behavior = behavior ?? throw new ArgumentNullException(nameof(behavior));
            _NameOf = nameOf ?? throw new ArgumentNullException(nameof(nameOf));
        }

        /// <inheritdoc />
        public override Task<int> StartAsync(string workingDirectory, string prompt, Dictionary<string, string>? environment = null, string? logFilePath = null, string? finalMessageFilePath = null, string? model = null, Captain? captain = null, bool isolateLaunch = true, int mcpPort = 0, bool showThinking = false, CancellationToken token = default)
        {
            int processId = Interlocked.Increment(ref _Next);
            CancellationTokenSource stop = new CancellationTokenSource();
            _Running[processId] = stop;
            Dictionary<string, string> variables = new Dictionary<string, string>(environment ?? new Dictionary<string, string>());
            if (SecretMaterial != null)
                foreach (KeyValuePair<string, string> variable in SecretMaterial.Environment) variables[variable.Key] = variable.Value;
            string name = _NameOf(workingDirectory + "\n" + prompt);
            ScriptedCaptainRun run = new ScriptedCaptainRun(name, true, prompt, workingDirectory, _Behavior.NextCaptainLaunch(name), McpRelayUrl ?? McpUrl ?? "", McpSessionToken, line => RaiseStdout(processId, line), stop.Token) { Environment = variables };
            run.AskedOverMcp = true;
            run.AsksEveryTool = AskEveryTool && PermissionPromptTool != null;
            RaiseProcessStarted(processId);
            _ = Task.Run(async () =>
            {
                int code = 1;
                try
                {
                    await _Behavior.OnLaunch!(run).PlayAsync(run).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(finalMessageFilePath)) File.WriteAllText(finalMessageFilePath, String.Join("\n", run.Lines));
                    await Task.Delay(500, stop.Token).ConfigureAwait(false);
                    code = run.ExitCode;
                }
                catch (Exception ex)
                {
                    _Behavior.Errors.Enqueue(ex.GetType().Name + ": " + ex.Message);
                }

                _Running.TryRemove(processId, out _);
                RaiseProcessExited(processId, code);
            });
            return Task.FromResult(processId);
        }

        /// <inheritdoc />
        public override Task StopAsync(int processId, CancellationToken token = default)
        {
            return _Running.TryGetValue(processId, out CancellationTokenSource? stop) ? stop.CancelAsync() : Task.CompletedTask;
        }

        /// <inheritdoc />
        public override Task<bool> IsRunningAsync(int processId, CancellationToken token = default)
        {
            return Task.FromResult(_Running.ContainsKey(processId));
        }
    }
}
