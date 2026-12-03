namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The stage budget clock (R17-4.4). A stage's elapsed time counts while it runs (Assigned, InProgress, Testing,
    /// Verifying), across relaunches of the same stage on its captain, and never while it waits Pending for capacity or
    /// sits in Review for a person. A reroute or escalation for time starts the next captain with the full budget.
    /// Applied by the checked transition, so every status change keeps it.
    /// </summary>
    public static class StageBudgetClock
    {
        #region Public-Methods

        /// <summary>
        /// Whether the clock runs in a status.
        /// </summary>
        /// <param name="status">Mission status.</param>
        /// <returns>True for Assigned, InProgress, Testing and Verifying.</returns>
        public static bool IsRunning(MissionStatusEnum status)
        {
            return status == MissionStatusEnum.Assigned || status == MissionStatusEnum.InProgress
                || status == MissionStatusEnum.Testing || status == MissionStatusEnum.Verifying;
        }

        /// <summary>
        /// Open or close the running segment for a status change.
        /// </summary>
        /// <param name="mission">The stage.</param>
        /// <param name="from">Status before.</param>
        /// <param name="to">Status after.</param>
        /// <param name="utcNow">Current time.</param>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static void Apply(Mission mission, MissionStatusEnum from, MissionStatusEnum to, DateTime utcNow)
        {
            ArgumentNullException.ThrowIfNull(mission);
            bool wasRunning = IsRunning(from) && mission.StageSegmentStartedUtc.HasValue;
            bool running = IsRunning(to);
            if (wasRunning && !running)
            {
                DateTime started = mission.StageSegmentStartedUtc!.Value;
                if (utcNow > started) mission.StageElapsedMs += (long)(utcNow - started).TotalMilliseconds;
                mission.StageSegmentStartedUtc = null;
            }
            else if (running && !mission.StageSegmentStartedUtc.HasValue)
            {
                mission.StageSegmentStartedUtc = utcNow;
            }
        }

        /// <summary>
        /// Whether a stage has used its budget.
        /// </summary>
        /// <param name="mission">The stage.</param>
        /// <param name="settings">Its effective time settings.</param>
        /// <param name="utcNow">Current time.</param>
        /// <returns>True when a budget is set and the elapsed time reached it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission or settings is null.</exception>
        public static bool IsOverBudget(Mission mission, StageTimeSettings settings, DateTime utcNow)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ArgumentNullException.ThrowIfNull(settings);
            if (!settings.StageBudgetMinutes.HasValue) return false;
            return mission.StageElapsed(utcNow) >= TimeSpan.FromMinutes(settings.StageBudgetMinutes.Value);
        }

        #endregion
    }
}
