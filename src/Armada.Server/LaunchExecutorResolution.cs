namespace Armada.Server
{
    using System;
    using Armada.Runtimes.Interfaces;

    /// <summary>
    /// Where a mission launch runs, and, when it fell back to the Admiral host because the chosen Harbor does not
    /// have the mission's dock, which Harbor that was and why.
    /// </summary>
    internal sealed class LaunchExecutorResolution
    {
        /// <summary>Where the launch runs.</summary>
        public IHostProcessExecutor Executor { get; set; }

        /// <summary>The Harbor that lacked the dock, when the launch fell back.</summary>
        public string? DockMissingHarborId { get; set; } = null;

        /// <summary>Why the launch fell back.</summary>
        public string? DockMissingReason { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="executor">Where the launch runs.</param>
        public LaunchExecutorResolution(IHostProcessExecutor executor)
        {
            Executor = executor;
        }
    }
}
