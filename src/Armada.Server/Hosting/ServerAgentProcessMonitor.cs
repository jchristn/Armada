namespace Armada.Server.Hosting
{
    using System;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;

    /// <summary>
    /// The Admiral server's <see cref="IAgentProcessMonitor"/> (R17-3.1): local processes from the agent lifecycle
    /// handler, Harbor-owned ones from the Harbor connections. Both are built after the Admiral, so they are resolved
    /// on each call; before they exist every answer is "not tracked", as when the hooks were unset.
    /// Thread safety: every member is safe to call from any thread.
    /// </summary>
    internal sealed class ServerAgentProcessMonitor : IAgentProcessMonitor
    {
        #region Private-Members

        private readonly Func<AgentLifecycleHandler?> _Lifecycle;
        private readonly Func<HarborConnectionManager?> _Harbors;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="lifecycle">Resolves the agent lifecycle handler.</param>
        /// <param name="harbors">Resolves the Harbor connection manager.</param>
        /// <exception cref="ArgumentNullException">Thrown when either resolver is null.</exception>
        internal ServerAgentProcessMonitor(Func<AgentLifecycleHandler?> lifecycle, Func<HarborConnectionManager?> harbors)
        {
            _Lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
            _Harbors = harbors ?? throw new ArgumentNullException(nameof(harbors));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public bool IsProcessTracked(int processId)
        {
            return _Lifecycle()?.IsProcessTracked(processId) == true;
        }

        /// <inheritdoc />
        public bool IsProcessExitHandled(int processId)
        {
            return _Lifecycle()?.IsProcessExitHandled(processId) == true;
        }

        /// <inheritdoc />
        public bool IsRemoteProcessTracked(int processId)
        {
            return _Harbors()?.IsProcessTracked(processId) == true;
        }

        /// <inheritdoc />
        public bool IsProcessAwaitingReconnect(int processId)
        {
            return _Harbors()?.IsProcessAwaitingReconnect(processId) == true;
        }

        /// <inheritdoc />
        public DateTime? GetToolWaitStartedUtc(int processId)
        {
            return _Lifecycle()?.GetToolWaitStartedUtc(processId);
        }

        /// <inheritdoc />
        public string? DescribeRunningWork(int processId)
        {
            string? commands = IsRemoteProcessTracked(processId) ? null : RunningCommands.Describe(processId);
            if (commands != null) return "still running: " + commands;
            string? last = _Lifecycle()?.GetLastActivity(processId);
            return String.IsNullOrWhiteSpace(last) ? null : "last seen doing: " + last;
        }

        #endregion
    }
}
