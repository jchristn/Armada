namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// What <c>armada status --work</c> says about an unfinished mission. It repeats what the Admiral recorded and never
    /// guesses a reason.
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
            StatusWorkRow item = new StatusWorkRow
            {
                MissionId = mission.Id,
                Title = mission.Title,
                State = mission.Status,
                VesselId = mission.VesselId,
                HarborId = mission.AssignedHarborId,
                DockId = mission.DockId,
                SinceUtc = Since(mission),
                Reason = Reason(mission)
            };
            SetNext(item, mission);
            return item;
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

        private static string? Reason(Mission mission)
        {
            if (!String.IsNullOrWhiteSpace(mission.AssignmentBlocker?.Summary)) return mission.AssignmentBlocker.Summary;
            if (mission.Status == MissionStatusEnum.WorkProduced && EffectiveLanding.IsHeld(mission)) return "The landing is held until someone allows it.";
            if (!String.IsNullOrWhiteSpace(mission.FailureReason)) return mission.FailureReason;
            return mission.FailureKind.HasValue ? "Failure kind: " + mission.FailureKind.Value : null;
        }

        private static void SetNext(StatusWorkRow item, Mission mission)
        {
            switch (mission.Status)
            {
                case MissionStatusEnum.Pending:
                    string? advice = mission.AssignmentBlocker?.Advice.Select(a => a.Text).FirstOrDefault(t => !String.IsNullOrWhiteSpace(t));
                    item.Next = advice ?? "Starts when a captain takes it";
                    return;
                case MissionStatusEnum.Assigned:
                    item.Next = "The captain starts it";
                    return;
                case MissionStatusEnum.InProgress:
                case MissionStatusEnum.Testing:
                    item.Next = "The captain works on it";
                    return;
                case MissionStatusEnum.Verifying:
                    item.Next = "The checks of the stage finish";
                    return;
                case MissionStatusEnum.WorkProduced:
                    item.Next = "Land the work, if it does not land by itself";
                    item.NextCommand = "armada mission retry-landing " + mission.Id;
                    return;
                case MissionStatusEnum.LandingFailed:
                    item.Next = "Retry the landing";
                    item.NextCommand = "armada mission retry-landing " + mission.Id;
                    return;
                case MissionStatusEnum.PullRequestOpen:
                    item.Next = "Merge the pull request" + (String.IsNullOrWhiteSpace(mission.PrUrl) ? "" : ": " + mission.PrUrl);
                    return;
                case MissionStatusEnum.Review:
                    item.Next = "Approve or deny the review";
                    item.NextCommand = "armada inbox";
                    return;
                case MissionStatusEnum.WaitingForApproval:
                case MissionStatusEnum.AwaitingAnswer:
                case MissionStatusEnum.AwaitingAmendment:
                    item.Next = "It goes on after the answer; Needs You lists what you can answer";
                    item.NextCommand = "armada inbox";
                    return;
                case MissionStatusEnum.Blocked:
                    SetBlocked(item, mission);
                    return;
                default:
                    item.Next = "See the mission";
                    item.NextCommand = "armada mission show " + mission.Id;
                    return;
            }
        }

        private static void SetBlocked(StatusWorkRow item, Mission mission)
        {
            if (MissionRestartRules.IsHeldOverBudget(mission))
            {
                item.Next = "Restart it with a longer stage budget";
                item.NextCommand = "armada mission restart " + mission.Id + " --stage-budget <minutes>";
                return;
            }

            if (String.IsNullOrEmpty(mission.DependsOnMissionId))
            {
                item.Next = "See the mission";
                item.NextCommand = "armada mission show " + mission.Id;
                return;
            }

            item.Next = "Restart the stage it depends on, if that one failed";
            item.NextCommand = "armada mission show " + mission.DependsOnMissionId;
        }

        #endregion
    }
}
