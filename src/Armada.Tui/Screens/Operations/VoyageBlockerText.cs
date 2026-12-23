namespace Armada.Tui.Screens.Operations
{
    using Armada.Core.Enums;

    /// <summary>
    /// English labels (translation keys) for voyage blockers (R17-6.5). The dashboard uses the same strings.
    /// </summary>
    public static class VoyageBlockerText
    {
        /// <summary>
        /// The label of a blocker reason.
        /// </summary>
        /// <param name="reason">Reason.</param>
        /// <returns>English label.</returns>
        public static string Label(VoyageBlockerReasonEnum reason)
        {
            switch (reason)
            {
                case VoyageBlockerReasonEnum.WaitingForCapacity: return "Waiting for capacity";
                case VoyageBlockerReasonEnum.Frozen: return "Frozen";
                case VoyageBlockerReasonEnum.WaitingOnDependency: return "Waiting on another stage";
                case VoyageBlockerReasonEnum.HeldForReview: return "Held for review";
                case VoyageBlockerReasonEnum.WaitingForApproval: return "Waiting for approval";
                case VoyageBlockerReasonEnum.AwaitingAnswer: return "Waiting for an answer";
                case VoyageBlockerReasonEnum.AwaitingAmendment: return "Waiting for a plan change";
                case VoyageBlockerReasonEnum.AwaitingLanding: return "Awaiting landing";
                case VoyageBlockerReasonEnum.LandingInProgress: return "Landing in progress";
                case VoyageBlockerReasonEnum.LandingFailed: return "Landing failed";
                case VoyageBlockerReasonEnum.BackingOff: return "Backing off";
                case VoyageBlockerReasonEnum.OverBudget: return "Over budget";
                case VoyageBlockerReasonEnum.PausedForPerson: return "Needs a person";
                case VoyageBlockerReasonEnum.RecoveryPending: return "Recovery pending";
                case VoyageBlockerReasonEnum.NoEligibleCaptain: return "No eligible captain";
                default: return "Unknown";
            }
        }

        /// <summary>
        /// The label of a suggested action.
        /// </summary>
        /// <param name="kind">Action.</param>
        /// <returns>English label.</returns>
        public static string ActionLabel(VoyageBlockerActionEnum kind)
        {
            switch (kind)
            {
                case VoyageBlockerActionEnum.RetryLanding: return "Retry landing";
                case VoyageBlockerActionEnum.ReleaseHold: return "Release hold";
                case VoyageBlockerActionEnum.ExtendBudget: return "Extend budget";
                case VoyageBlockerActionEnum.ChooseCaptain: return "Choose captain";
                case VoyageBlockerActionEnum.EditVessel: return "Change parallel voyages";
                default: return "Restart stage";
            }
        }

        /// <summary>
        /// True when the reason needs a person rather than clearing by itself.
        /// </summary>
        /// <param name="reason">Reason.</param>
        /// <returns>True for Frozen, LandingFailed, OverBudget, PausedForPerson, NoEligibleCaptain, HeldForReview, WaitingForApproval and AwaitingAnswer.</returns>
        public static bool NeedsPerson(VoyageBlockerReasonEnum reason)
        {
            return reason == VoyageBlockerReasonEnum.Frozen || reason == VoyageBlockerReasonEnum.LandingFailed || reason == VoyageBlockerReasonEnum.OverBudget
                || reason == VoyageBlockerReasonEnum.PausedForPerson || reason == VoyageBlockerReasonEnum.NoEligibleCaptain
                || reason == VoyageBlockerReasonEnum.HeldForReview || reason == VoyageBlockerReasonEnum.WaitingForApproval || reason == VoyageBlockerReasonEnum.AwaitingAnswer;
        }
    }
}
