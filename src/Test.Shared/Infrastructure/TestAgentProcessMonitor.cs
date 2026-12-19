namespace Test.Shared.Infrastructure
{
    using System;
    using Armada.Core.Services.Hosting;

    /// <summary>
    /// A settable <see cref="IAgentProcessMonitor"/> for tests (R17-3.1). Each answer comes from its delegate; an unset
    /// delegate answers "not tracked" (false, or null for the tool wait), as an unset hook did before 1.7.0.
    /// </summary>
    public sealed class TestAgentProcessMonitor : IAgentProcessMonitor
    {
        #region Public-Members

        /// <summary>Answer for <see cref="IsProcessTracked"/>, or null for false.</summary>
        public Func<int, bool>? Tracked { get; set; } = null;

        /// <summary>Answer for <see cref="IsProcessExitHandled"/>, or null for false.</summary>
        public Func<int, bool>? ExitHandled { get; set; } = null;

        /// <summary>Answer for <see cref="IsRemoteProcessTracked"/>, or null for false.</summary>
        public Func<int, bool>? RemoteTracked { get; set; } = null;

        /// <summary>Answer for <see cref="IsProcessAwaitingReconnect"/>, or null for false.</summary>
        public Func<int, bool>? AwaitingReconnect { get; set; } = null;

        /// <summary>Answer for <see cref="GetToolWaitStartedUtc"/>, or null for no outstanding tool call.</summary>
        public Func<int, DateTime?>? ToolWaitStartedUtc { get; set; } = null;

        /// <summary>Answer for <see cref="DescribeRunningWork"/>, or null for nothing known.</summary>
        public Func<int, string?>? RunningWork { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public bool IsProcessTracked(int processId) => Tracked?.Invoke(processId) == true;

        /// <inheritdoc />
        public bool IsProcessExitHandled(int processId) => ExitHandled?.Invoke(processId) == true;

        /// <inheritdoc />
        public bool IsRemoteProcessTracked(int processId) => RemoteTracked?.Invoke(processId) == true;

        /// <inheritdoc />
        public bool IsProcessAwaitingReconnect(int processId) => AwaitingReconnect?.Invoke(processId) == true;

        /// <inheritdoc />
        public DateTime? GetToolWaitStartedUtc(int processId) => ToolWaitStartedUtc?.Invoke(processId);

        /// <inheritdoc />
        public string? DescribeRunningWork(int processId) => RunningWork?.Invoke(processId);

        #endregion
    }
}
