namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Which missions a restart accepts and the two changes a restart can carry for a stage held over its time budget
    /// (R17-6.4): a longer stage budget and a captain chosen by a person. Shared by REST, MCP and the WebSocket command.
    /// </summary>
    public static class MissionRestartRules
    {
        #region Public-Members

        /// <summary>The refusal text for a mission a restart does not accept.</summary>
        public const string RestartableText = "Only Pending, Failed, LandingFailed, or Cancelled missions, a stage held over its time budget, or a paused Codex task, can be restarted";

        #endregion

        #region Public-Methods

        /// <summary>
        /// True when a restart accepts the mission: Pending, Failed, LandingFailed, Cancelled, or Blocked because it was
        /// held for a person over its time budget.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>True when it can be restarted.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static bool CanRestart(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            return mission.Status == MissionStatusEnum.Pending || mission.Status == MissionStatusEnum.Failed
                || mission.Status == MissionStatusEnum.Cancelled || mission.Status == MissionStatusEnum.LandingFailed
                || IsHeldOverBudget(mission)
                || (mission.Status == MissionStatusEnum.Blocked && CodexIdleHold.HasCheckpoint(mission));
        }

        /// <summary>
        /// True when the mission is a stage held Blocked for a person after it used its time budget (R17-4.5).
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>True when held over budget.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static bool IsHeldOverBudget(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            return mission.Status == MissionStatusEnum.Blocked && mission.FailureKind == MissionFailureKindEnum.MaxRuntimeExceeded;
        }

        /// <summary>
        /// Apply a restart's optional changes to the mission before it restarts: a stage budget, which must exceed the
        /// time the stage already ran, and a captain, which must exist in the mission's tenant and becomes a strict pin.
        /// Either one clears the stage's reroute exclusions.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="mission">Mission about to restart.</param>
        /// <param name="stageBudgetMinutes">New stage budget in minutes, or null to keep it.</param>
        /// <param name="requestedCaptainId">Captain to run the stage, or null to keep routing as it is.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or mission is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the budget is outside [1, 1440].</exception>
        /// <exception cref="ArgumentException">Thrown when the budget does not exceed the time already run, or the captain is not found.</exception>
        public static async Task ApplyAsync(DatabaseDriver database, Mission mission, int? stageBudgetMinutes, string? requestedCaptainId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(mission);
            if (stageBudgetMinutes.HasValue)
            {
                StageTimeLimits.CheckStageBudgetMinutes(stageBudgetMinutes, nameof(stageBudgetMinutes));
                if (mission.StageElapsedMs >= stageBudgetMinutes.Value * 60000L)
                    throw new ArgumentException("stageBudgetMinutes must exceed the " + Math.Ceiling(mission.StageElapsedMs / 60000.0) + " min the stage already ran.", nameof(stageBudgetMinutes));
                mission.StageBudgetMinutes = stageBudgetMinutes.Value;
            }

            if (!String.IsNullOrWhiteSpace(requestedCaptainId))
            {
                string captainId = requestedCaptainId.Trim();
                if (CodexIdleHold.HasCheckpoint(mission) && captainId != mission.CaptainId)
                    throw new ArgumentException("Resume the checkpoint with its original captain.", nameof(requestedCaptainId));
                Captain? captain = await database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
                if (captain == null || (!String.IsNullOrEmpty(mission.TenantId) && !String.Equals(captain.TenantId, mission.TenantId, StringComparison.Ordinal)))
                    throw new ArgumentException("Captain not found: " + captainId, nameof(requestedCaptainId));
                mission.CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = captain.Id, Strict = true };
                mission.CaptainTargetSource = CaptainTargetSourceEnum.Mission;
                mission.RequestedCaptainId = captain.Id;
            }

            // A person's budget or captain choice replaces the time verdict: the captains the stage was rerouted away
            // from become eligible again (StageReroutes zero means the router no longer reads the exclusions).
            if (stageBudgetMinutes.HasValue || !String.IsNullOrWhiteSpace(requestedCaptainId)) mission.StageReroutes = 0;
        }

        #endregion
    }
}
