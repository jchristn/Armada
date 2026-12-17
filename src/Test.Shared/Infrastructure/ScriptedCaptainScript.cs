namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    /// <summary>
    /// What a scripted captain does in one launch: an ordered list of tool calls, lines, files and commits. Steps run one
    /// after another with no model behind them, so the same script on the same state does the same thing every time.
    /// </summary>
    public sealed class ScriptedCaptainScript
    {
        #region Private-Members

        private readonly List<Func<ScriptedCaptainRun, Task>> _Steps = new List<Func<ScriptedCaptainRun, Task>>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Call an MCP tool.
        /// </summary>
        /// <param name="tool">Tool name.</param>
        /// <param name="arguments">Arguments: an object to serialize, or null for none.</param>
        /// <returns>This script.</returns>
        public ScriptedCaptainScript Call(string tool, object? arguments = null)
        {
            return Then(run => run.CallAsync(tool, arguments));
        }

        /// <summary>
        /// Call an MCP tool with arguments computed from the run, such as an id an earlier call returned.
        /// </summary>
        /// <param name="tool">Tool name.</param>
        /// <param name="arguments">Computes the arguments.</param>
        /// <returns>This script.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="arguments"/> is null.</exception>
        public ScriptedCaptainScript CallWith(string tool, Func<ScriptedCaptainRun, object?> arguments)
        {
            if (arguments == null) throw new ArgumentNullException(nameof(arguments));
            return Then(run => run.CallAsync(tool, arguments(run)));
        }

        /// <summary>
        /// Say a line.
        /// </summary>
        /// <param name="line">Line.</param>
        /// <returns>This script.</returns>
        public ScriptedCaptainScript Say(string line)
        {
            return Then(run =>
            {
                run.Say(line);
                return Task.CompletedTask;
            });
        }

        /// <summary>
        /// Write a file and commit it.
        /// </summary>
        /// <param name="relativePath">Path below the working directory, with forward slashes.</param>
        /// <param name="content">Content.</param>
        /// <returns>This script.</returns>
        public ScriptedCaptainScript CommitFile(string relativePath, string content)
        {
            return Then(run =>
            {
                run.WriteFile(relativePath, content);
                run.Commit("Add " + relativePath);
                return Task.CompletedTask;
            });
        }

        /// <summary>
        /// Submit a complete stage result through <c>armada_submit_result</c>.
        /// </summary>
        /// <param name="summary">Summary of the work.</param>
        /// <returns>This script.</returns>
        public ScriptedCaptainScript SubmitResult(string summary)
        {
            return Call("armada_submit_result", new { status = "complete", summary = summary });
        }

        /// <summary>
        /// Wait for something outside the script, such as a gate a test opens. A stopped launch stops waiting.
        /// </summary>
        /// <param name="gate">What to wait for.</param>
        /// <returns>This script.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="gate"/> is null.</exception>
        public ScriptedCaptainScript WaitFor(Task gate)
        {
            if (gate == null) throw new ArgumentNullException(nameof(gate));
            return Then(run => gate.WaitAsync(run.Token));
        }

        /// <summary>
        /// Report an exit code. Later steps still run.
        /// </summary>
        /// <param name="code">Exit code.</param>
        /// <returns>This script.</returns>
        public ScriptedCaptainScript Exit(int code)
        {
            return Then(run =>
            {
                run.ExitCode = code;
                return Task.CompletedTask;
            });
        }

        /// <summary>
        /// Do anything else: branch on an earlier answer, repeat a call, misbehave.
        /// </summary>
        /// <param name="step">Step.</param>
        /// <returns>This script.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="step"/> is null.</exception>
        public ScriptedCaptainScript Then(Func<ScriptedCaptainRun, Task> step)
        {
            _Steps.Add(step ?? throw new ArgumentNullException(nameof(step)));
            return this;
        }

        /// <summary>
        /// Play every step in order.
        /// </summary>
        /// <param name="run">The launch to play in.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="run"/> is null.</exception>
        public async Task PlayAsync(ScriptedCaptainRun run)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            foreach (Func<ScriptedCaptainRun, Task> step in _Steps)
            {
                run.Token.ThrowIfCancellationRequested();
                await step(run).ConfigureAwait(false);
            }
        }

        #endregion
    }
}
