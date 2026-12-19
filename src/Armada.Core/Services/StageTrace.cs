namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The span of a stage's attempt: one captain process of a mission, from its launch to its exit. Thread safe.
    /// </summary>
    public static class StageTrace
    {
        /// <summary>
        /// Outcome of an attempt whose process did not start.
        /// </summary>
        public const string LaunchFailed = "launch_failed";

        /// <summary>
        /// Start and hold the span of an attempt. Call after <see cref="LineageTrace.EnsureAsync"/>.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="runtime">What the captain runs.</param>
        /// <param name="resumed">Whether a process that ran before the Admiral started goes on.</param>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static void Started(Mission mission, AgentRuntimeEnum runtime, bool resumed)
        {
            ArgumentNullException.ThrowIfNull(mission);
            Activity? ambient = Activity.Current;
            Activity? span = LineageTrace.Start(LineageTrace.StageSpan, RunWork.Of(mission));
            // It ends in another flow of work, so it is found by its mission and not by the current activity.
            Activity.Current = ambient;
            if (span == null) return;
            span.SetTag("armada.runtime", TelemetryLabel.Name(runtime));
            if (mission.CaptainId != null) span.SetTag("armada.captain.id", mission.CaptainId);
            if (resumed) span.SetTag("armada.resumed", true);
            HeldSpans.Hold(mission.Id, span);
        }

        /// <summary>
        /// End the span of an attempt whose process exited.
        /// </summary>
        /// <param name="missionId">Mission.</param>
        /// <param name="exit">How it exited.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Exited(string missionId, RuntimeExitInfo exit)
        {
            ArgumentNullException.ThrowIfNull(missionId);
            ArgumentNullException.ThrowIfNull(exit);
            bool failed = exit.ExitCode != 0;
            HeldSpans.End(missionId, failed ? "exited_with_error" : "exited", failed);
        }
    }
}
