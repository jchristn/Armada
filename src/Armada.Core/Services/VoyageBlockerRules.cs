namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The pure parts of the voyage blocker explainer (R17-6.2): which reason an assignment blocker or merge entry
    /// status maps to, the actions each reason suggests, and the order blockers are listed in. Thread safe.
    /// </summary>
    public static class VoyageBlockerRules
    {
        #region Public-Methods

        /// <summary>
        /// The voyage blocker reason for a Pending stage's assignment blocker.
        /// </summary>
        /// <param name="reason">The assignment blocker reason.</param>
        /// <returns>The voyage blocker reason.</returns>
        public static VoyageBlockerReasonEnum ForAssignment(MissionAssignmentBlockerReasonEnum reason)
        {
            switch (reason)
            {
                case MissionAssignmentBlockerReasonEnum.DependencyNotFinished:
                case MissionAssignmentBlockerReasonEnum.DependencyHandoffPending:
                case MissionAssignmentBlockerReasonEnum.WaitingForVoyageWorkers:
                case MissionAssignmentBlockerReasonEnum.ParentNotFinished:
                    return VoyageBlockerReasonEnum.WaitingOnDependency;
                case MissionAssignmentBlockerReasonEnum.NoCaptains:
                case MissionAssignmentBlockerReasonEnum.NoEligibleCaptain:
                case MissionAssignmentBlockerReasonEnum.NoCaptainInAllowedSet:
                case MissionAssignmentBlockerReasonEnum.EndpointUnavailable:
                case MissionAssignmentBlockerReasonEnum.HarborLacksRuntimeLogins:
                case MissionAssignmentBlockerReasonEnum.LoginInactive:
                case MissionAssignmentBlockerReasonEnum.LoginSignedOut:
                case MissionAssignmentBlockerReasonEnum.AllowanceExhausted:
                    return VoyageBlockerReasonEnum.NoEligibleCaptain;
                case MissionAssignmentBlockerReasonEnum.Frozen:
                    return VoyageBlockerReasonEnum.Frozen;
                case MissionAssignmentBlockerReasonEnum.LaunchFailing:
                    return VoyageBlockerReasonEnum.BackingOff;
                case MissionAssignmentBlockerReasonEnum.VesselMissing:
                case MissionAssignmentBlockerReasonEnum.VesselMisconfigured:
                case MissionAssignmentBlockerReasonEnum.RemoteUnavailable:
                    return VoyageBlockerReasonEnum.PausedForPerson;
                // Nobody has to act on a dock that is being released; the detail says it when a person's checkout has the branch.
                case MissionAssignmentBlockerReasonEnum.BranchHeld:
                default:
                    return VoyageBlockerReasonEnum.WaitingForCapacity;
            }
        }

        /// <summary>
        /// The voyage blocker reason for a stage whose work sits in the merge queue.
        /// </summary>
        /// <param name="status">The merge entry status.</param>
        /// <returns>LandingInProgress while the queue tests or merges it, LandingFailed when it failed, otherwise AwaitingLanding.</returns>
        public static VoyageBlockerReasonEnum ForMergeEntry(MergeStatusEnum status)
        {
            switch (status)
            {
                case MergeStatusEnum.Testing:
                case MergeStatusEnum.Passed:
                    return VoyageBlockerReasonEnum.LandingInProgress;
                case MergeStatusEnum.Failed:
                    return VoyageBlockerReasonEnum.LandingFailed;
                default:
                    return VoyageBlockerReasonEnum.AwaitingLanding;
            }
        }

        /// <summary>
        /// The suggested actions for a blocker on a stage.
        /// </summary>
        /// <param name="reason">The blocker reason.</param>
        /// <param name="mission">The stage.</param>
        /// <param name="detailCode">The blocker's detail code, such as the assignment blocker reason; null when none.</param>
        /// <returns>The actions, most useful first; empty when the blocker clears by itself.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static List<VoyageBlockerAction> ActionsFor(VoyageBlockerReasonEnum reason, Mission mission, string? detailCode = null)
        {
            ArgumentNullException.ThrowIfNull(mission);
            List<VoyageBlockerAction> actions = new List<VoyageBlockerAction>();
            string path = "/api/v1/missions/" + mission.Id;
            switch (reason)
            {
                case VoyageBlockerReasonEnum.LandingFailed:
                    actions.Add(Action(VoyageBlockerActionEnum.RetryLanding, "POST", path + "/retry-landing", "Try to land the work again"));
                    actions.Add(Action(VoyageBlockerActionEnum.RestartStage, "POST", path + "/restart", "Run the stage again"));
                    break;
                case VoyageBlockerReasonEnum.AwaitingLanding:
                    if (mission.Status == MissionStatusEnum.WorkProduced && EffectiveLanding.IsHeld(mission))
                        actions.Add(Action(VoyageBlockerActionEnum.RetryLanding, "POST", path + "/retry-landing", "Allow the landing and land the work"));
                    break;
                case VoyageBlockerReasonEnum.HeldForReview:
                    actions.Add(Action(VoyageBlockerActionEnum.ReleaseHold, "POST", path + "/review/approve", "Approve the review and continue"));
                    break;
                case VoyageBlockerReasonEnum.OverBudget:
                    if (mission.Status == MissionStatusEnum.Blocked)
                    {
                        actions.Add(Action(VoyageBlockerActionEnum.ExtendBudget, "POST", path + "/restart", "Give the stage a longer budget and run it again (stageBudgetMinutes)"));
                        actions.Add(Action(VoyageBlockerActionEnum.ChooseCaptain, "POST", path + "/restart", "Run the stage on a captain you choose (requestedCaptainId)"));
                        actions.Add(Action(VoyageBlockerActionEnum.RestartStage, "POST", path + "/restart", "Run the stage again with the same budget"));
                    }
                    break;
                case VoyageBlockerReasonEnum.NoEligibleCaptain:
                case VoyageBlockerReasonEnum.WaitingForCapacity:
                case VoyageBlockerReasonEnum.BackingOff:
                    if (mission.Status == MissionStatusEnum.Pending
                        && detailCode == nameof(MissionAssignmentBlockerReasonEnum.VesselVoyageLimit)
                        && !String.IsNullOrEmpty(mission.VesselId))
                        actions.Add(Action(VoyageBlockerActionEnum.EditVessel, "PUT", "/api/v1/vessels/" + mission.VesselId, "Let the vessel run more voyages at once (MaxParallelVoyages)"));
                    // Another captain needs the same branch on the same host.
                    if (mission.Status == MissionStatusEnum.Pending && detailCode != nameof(MissionAssignmentBlockerReasonEnum.BranchHeld))
                        actions.Add(Action(VoyageBlockerActionEnum.ChooseCaptain, "POST", path + "/restart", "Run the stage on a captain you choose (requestedCaptainId)"));
                    break;
                case VoyageBlockerReasonEnum.PausedForPerson:
                    if (mission.Status == MissionStatusEnum.Blocked)
                        actions.Add(Action(VoyageBlockerActionEnum.RestartStage, "PUT", path + "/status", "Return the stage to Pending (status Pending)"));
                    else if (mission.Status == MissionStatusEnum.Failed)
                        actions.Add(Action(VoyageBlockerActionEnum.RestartStage, "POST", path + "/restart", "Run the stage again"));
                    break;
            }

            return actions;
        }

        /// <summary>
        /// Order blockers: the stages holding the voyage come first, the one held longest first; stages that only wait
        /// on another stage come after them, also longest first.
        /// </summary>
        /// <param name="blockers">Blockers.</param>
        /// <returns>A new ordered list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when blockers is null.</exception>
        public static List<VoyageBlocker> Order(IEnumerable<VoyageBlocker> blockers)
        {
            ArgumentNullException.ThrowIfNull(blockers);
            List<VoyageBlocker> ordered = new List<VoyageBlocker>(blockers);
            ordered.Sort((a, b) =>
            {
                int dependency = (a.Reason == VoyageBlockerReasonEnum.WaitingOnDependency).CompareTo(b.Reason == VoyageBlockerReasonEnum.WaitingOnDependency);
                if (dependency != 0) return dependency;
                int since = a.SinceUtc.CompareTo(b.SinceUtc);
                return since != 0 ? since : String.CompareOrdinal(a.MissionId, b.MissionId);
            });
            return ordered;
        }

        #endregion

        #region Private-Methods

        private static VoyageBlockerAction Action(VoyageBlockerActionEnum kind, string method, string path, string summary)
        {
            return new VoyageBlockerAction { Kind = kind, Method = method, Path = path, Summary = summary };
        }

        #endregion
    }
}
