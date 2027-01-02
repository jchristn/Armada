namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// What <c>armada status --work</c> says about an unfinished mission. The reason and the next
    /// step are the answer of the Admiral (<see cref="Mission.Standing"/>).
    /// </summary>
    public static class StatusWorkRules
    {
        #region Public-Members

        /// <summary>
        /// Every status that still needs something: all but the terminal ones of <see cref="MissionStateMachine"/>.
        /// </summary>
        public static IReadOnlyList<MissionStatusEnum> Statuses { get; } = Enum.GetValues<MissionStatusEnum>().Where(s => !MissionStateMachine.IsTerminal(s)).ToList();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Describe a mission.
        /// </summary>
        /// <param name="mission">Mission, as <c>GET /api/v1/missions/{id}</c> returns it.</param>
        /// <returns>The row, without the names of the vessel and the Harbor.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static StatusWorkRow Describe(Mission mission)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            // An Admiral before 2.2.0 sends no standing; then the same rules say what the mission alone shows.
            MissionStanding? standing = mission.Standing ?? MissionStandingRules.Describe(mission);
            return new StatusWorkRow
            {
                MissionId = mission.Id,
                Title = mission.Title,
                State = mission.Status,
                VesselId = mission.VesselId,
                HarborId = mission.AssignedHarborId,
                DockId = mission.DockId,
                SinceUtc = Since(mission),
                Reason = standing?.Reason,
                Next = standing?.NextStep ?? "",
                NextCommand = standing?.Command
            };
        }

        #endregion

        #region Private-Methods

        private static DateTime Since(Mission mission)
        {
            switch (mission.Status)
            {
                case MissionStatusEnum.Pending: return mission.ReadyUtc ?? mission.CreatedUtc;
                case MissionStatusEnum.Assigned: return mission.AssignedUtc ?? mission.LastUpdateUtc;
                case MissionStatusEnum.InProgress: return mission.StartedUtc ?? mission.LastUpdateUtc;
                case MissionStatusEnum.Review: return mission.ReviewRequestedUtc ?? mission.LastUpdateUtc;
                default: return mission.LastUpdateUtc;
            }
        }

        #endregion
    }
}
