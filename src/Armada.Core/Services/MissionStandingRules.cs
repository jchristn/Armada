namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Why an unfinished mission stands still, what comes next and the command for it. It repeats what the Admiral recorded
    /// and never guesses a reason. Each sentence of its own has a catalog key, which is the English template itself.
    /// </summary>
    public static class MissionStandingRules
    {
        #region Private-Members

        private const string _InboxCommand = "armada inbox";
        private const string _SeeMission = "See the mission";
        private const string _AfterAnswer = "It goes on after the answer; Needs You lists what you can answer";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Describe a mission.
        /// </summary>
        /// <param name="mission">Mission, with its AssignmentBlocker when it is Pending.</param>
        /// <param name="view">What the caller may see and do, or null for the mission alone.</param>
        /// <returns>The standing, or null for a finished mission.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static MissionStanding? Describe(Mission mission, MissionStandingView? view = null)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (MissionStateMachine.IsTerminal(mission.Status)) return null;
            view ??= new MissionStandingView();
            MissionStanding standing = new MissionStanding();

            if (mission.Status == MissionStatusEnum.WorkProduced)
            {
                // A stage with a stage after it hands its work on and never lands it.
                List<Mission> after = StagesAfter(mission.Id, view.Stages);
                if (after.Count > 0)
                {
                    SetStageAfter(standing, after, view);
                    return standing;
                }
            }

            SetReason(standing, mission);
            SetNext(standing, mission, view);
            return standing;
        }

        /// <summary>
        /// The stages that depend on a mission, in a fixed order.
        /// </summary>
        /// <param name="missionId">Mission.</param>
        /// <param name="stages">Missions of its voyage.</param>
        /// <returns>The stages directly after it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when stages is null.</exception>
        public static List<Mission> StagesAfter(string missionId, IEnumerable<Mission> stages)
        {
            ArgumentNullException.ThrowIfNull(stages);
            return stages.Where(m => m.DependsOnMissionId == missionId).OrderBy(m => m.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Whether a finished stage rests for ever: there are stages after it, and every one is Cancelled, Blocked or Failed.
        /// </summary>
        /// <param name="stagesAfter">The stages directly after it.</param>
        /// <returns>True when none of them can run.</returns>
        /// <exception cref="ArgumentNullException">Thrown when stagesAfter is null.</exception>
        public static bool NoneCanRun(IReadOnlyCollection<Mission> stagesAfter)
        {
            ArgumentNullException.ThrowIfNull(stagesAfter);
            return stagesAfter.Count > 0 && stagesAfter.All(m => m.Status == MissionStatusEnum.Cancelled || m.Status == MissionStatusEnum.Blocked || m.Status == MissionStatusEnum.Failed);
        }

        #endregion

        #region Private-Methods

        private static void SetReason(MissionStanding standing, Mission mission)
        {
            MissionAssignmentBlocker? blocker = mission.AssignmentBlocker;
            if (!String.IsNullOrWhiteSpace(blocker?.Summary))
            {
                standing.Reason = blocker.Summary;
                standing.ReasonKey = blocker.SummaryKey;
                standing.ReasonParams = blocker.SummaryParams;
            }
            else if (mission.Status == MissionStatusEnum.WorkProduced && EffectiveLanding.IsHeld(mission)) Because(standing, "The landing is held until someone allows it.");
            else if (!String.IsNullOrWhiteSpace(mission.FailureReason)) standing.Reason = mission.FailureReason;
            else if (mission.FailureKind.HasValue) Because(standing, "Failure kind: {{kind}}", "kind", mission.FailureKind.Value.ToString());
        }

        private static void SetNext(MissionStanding standing, Mission mission, MissionStandingView view)
        {
            switch (mission.Status)
            {
                case MissionStatusEnum.Pending:
                    string? advice = mission.AssignmentBlocker?.Advice.Select(a => a.Text).FirstOrDefault(t => !String.IsNullOrWhiteSpace(t));
                    if (advice != null) standing.NextStep = advice;
                    else Next(standing, "Starts when a captain takes it");
                    return;
                case MissionStatusEnum.Assigned:
                    Next(standing, "The captain starts it");
                    return;
                case MissionStatusEnum.InProgress:
                case MissionStatusEnum.Testing:
                    Next(standing, "The captain works on it");
                    return;
                case MissionStatusEnum.Verifying:
                    Next(standing, "The checks of the stage finish");
                    return;
                case MissionStatusEnum.WorkProduced:
                    Next(standing, "Land the work, if it does not land by itself", RetryLanding(mission, view));
                    return;
                case MissionStatusEnum.LandingFailed:
                    Next(standing, "Retry the landing", RetryLanding(mission, view));
                    return;
                case MissionStatusEnum.PullRequestOpen:
                    if (String.IsNullOrWhiteSpace(mission.PrUrl)) Next(standing, "Merge the pull request");
                    else Next(standing, "Merge the pull request: {{url}}", null, "url", mission.PrUrl);
                    return;
                case MissionStatusEnum.Review:
                    Next(standing, "Approve or deny the review", view.CanReview ? _InboxCommand : null);
                    return;
                case MissionStatusEnum.WaitingForApproval:
                case MissionStatusEnum.AwaitingAnswer:
                case MissionStatusEnum.AwaitingAmendment:
                    Next(standing, _AfterAnswer, _InboxCommand);
                    return;
                case MissionStatusEnum.Blocked:
                    SetBlocked(standing, mission, view);
                    return;
                default:
                    Next(standing, _SeeMission, Show(mission.Id));
                    return;
            }
        }

        private static void SetBlocked(MissionStanding standing, Mission mission, MissionStandingView view)
        {
            if (MissionRestartRules.IsHeldOverBudget(mission)) Next(standing, "Restart it with a longer stage budget", Restart(mission, view));
            else if (String.IsNullOrEmpty(mission.DependsOnMissionId)) Next(standing, _SeeMission, Show(mission.Id));
            else Next(standing, "Restart the stage it depends on, if that one failed", view.CanReadDependency ? Show(mission.DependsOnMissionId) : null);
        }

        private static void SetStageAfter(MissionStanding standing, List<Mission> after, MissionStandingView view)
        {
            if (NoneCanRun(after))
            {
                SetResting(standing, after, view);
                return;
            }

            // The one that needs a person most.
            Mission stage = after.Where(m => m.Status != MissionStatusEnum.Cancelled && m.Status != MissionStatusEnum.Blocked && m.Status != MissionStatusEnum.Failed).OrderBy(m => Rank(m.Status)).First();
            switch (stage.Status)
            {
                case MissionStatusEnum.LandingFailed:
                    Because(standing, "The stage after it could not land.");
                    Next(standing, "Retry the landing of that stage", RetryLanding(stage, view));
                    return;
                case MissionStatusEnum.Review:
                    Because(standing, "The stage after it waits for a review.");
                    Next(standing, "Approve or deny the review of that stage", view.CanReview ? _InboxCommand : null);
                    return;
                case MissionStatusEnum.WaitingForApproval:
                case MissionStatusEnum.AwaitingAnswer:
                case MissionStatusEnum.AwaitingAmendment:
                    Because(standing, "The stage after it waits for an answer.");
                    Next(standing, _AfterAnswer, _InboxCommand);
                    return;
                case MissionStatusEnum.PullRequestOpen:
                    Because(standing, "The pull request of the stage after it is open.");
                    if (String.IsNullOrWhiteSpace(stage.PrUrl)) Next(standing, "Merge the pull request");
                    else Next(standing, "Merge the pull request: {{url}}", null, "url", stage.PrUrl);
                    return;
                case MissionStatusEnum.Pending:
                    Because(standing, "The stage after it has not started yet.");
                    Next(standing, "See why that stage waits", Show(stage.Id));
                    return;
                case MissionStatusEnum.WorkProduced:
                    // That stage may rest itself; its own answer says so.
                    Because(standing, "The stage after it took the work over.");
                    Next(standing, "See what comes after that stage", Show(stage.Id));
                    return;
                case MissionStatusEnum.Complete:
                    Because(standing, "The stage after it took the work over.");
                    Next(standing, "It completes with its voyage");
                    return;
                default:
                    Because(standing, "The stage after it is at work.");
                    Next(standing, "That stage finishes");
                    return;
            }
        }

        private static void SetResting(MissionStanding standing, List<Mission> after, MissionStandingView view)
        {
            Mission? restart = after.FirstOrDefault(MissionRestartRules.CanRestart);
            if (after.Count > 1)
            {
                Because(standing, "None of the {{count}} stages after it can run.", "count", after.Count.ToString(CultureInfo.InvariantCulture));
                if (restart != null) Next(standing, "Restart one of those stages, or cancel this one", Restart(restart, view));
                else Next(standing, "See what blocks those stages", Show(after[0].Id));
                return;
            }

            MissionStatusEnum status = after[0].Status;
            Because(standing, status == MissionStatusEnum.Cancelled ? "The stage after it was cancelled." : status == MissionStatusEnum.Failed ? "The stage after it failed." : "The stage after it is blocked.");
            if (restart == null) Next(standing, "See what blocks that stage", Show(after[0].Id));
            else if (status == MissionStatusEnum.Blocked) Next(standing, "Restart that stage with a longer stage budget", Restart(restart, view));
            else Next(standing, "Restart that stage, or cancel this one", Restart(restart, view));
        }

        private static int Rank(MissionStatusEnum status)
        {
            if (status == MissionStatusEnum.LandingFailed) return 0;
            if (status == MissionStatusEnum.Review || MissionStateMachine.IsWaiting(status)) return 1;
            if (status == MissionStatusEnum.PullRequestOpen) return 2;
            if (status == MissionStatusEnum.Pending) return 3;
            if (status == MissionStatusEnum.WorkProduced) return 5;
            return status == MissionStatusEnum.Complete ? 6 : 4;
        }

        private static string Show(string missionId)
        {
            return "armada mission show " + missionId;
        }

        private static string? Restart(Mission mission, MissionStandingView view)
        {
            if (!view.CanRestart) return null;
            return "armada mission restart " + mission.Id + (MissionRestartRules.IsHeldOverBudget(mission) ? " --stage-budget <minutes>" : "");
        }

        private static string? RetryLanding(Mission mission, MissionStandingView view)
        {
            return view.CanRetryLanding ? "armada mission retry-landing " + mission.Id : null;
        }

        private static void Because(MissionStanding standing, string key, string? name = null, string? value = null)
        {
            standing.ReasonKey = key;
            standing.ReasonParams = Values(name, value);
            standing.Reason = Fill(key, standing.ReasonParams);
        }

        private static void Next(MissionStanding standing, string key, string? command = null, string? name = null, string? value = null)
        {
            standing.NextStepKey = key;
            standing.NextStepParams = Values(name, value);
            standing.NextStep = Fill(key, standing.NextStepParams);
            standing.Command = command;
        }

        private static Dictionary<string, string>? Values(string? name, string? value)
        {
            return name == null ? null : new Dictionary<string, string>(StringComparer.Ordinal) { [name] = value ?? "" };
        }

        private static string Fill(string key, Dictionary<string, string>? values)
        {
            return values == null ? key : ServerMessage.Fill(key, values);
        }

        #endregion
    }
}
