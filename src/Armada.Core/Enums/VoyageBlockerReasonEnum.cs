namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a stage keeps its voyage from finishing (R17-6.1). One value per blocker; <see cref="Unknown"/> is the last
    /// resort when no rule explains an open voyage.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum VoyageBlockerReasonEnum
    {
        /// <summary>The stage is ready but waits for a free captain, a slot under a limit, or the next dispatch pass.</summary>
        WaitingForCapacity,
        /// <summary>A freeze holds the stage until a person releases it (2.0.0).</summary>
        Frozen,
        /// <summary>The stage waits for an earlier stage, its parent, or the voyage's workers to finish.</summary>
        WaitingOnDependency,
        /// <summary>The stage finished and waits for a person to approve or deny its review.</summary>
        HeldForReview,
        /// <summary>The stage was stopped with its work kept and waits for a person to answer a command prompt (2.0.0).</summary>
        WaitingForApproval,
        /// <summary>The stage ended its run with its work kept and waits for the answer to an escalation (2.0.0).</summary>
        AwaitingAnswer,
        /// <summary>The stage ended its run with its work kept and waits for a change to the plan (2.0.0).</summary>
        AwaitingAmendment,
        /// <summary>The stage produced work that waits in the merge queue or for its pull request to merge.</summary>
        AwaitingLanding,
        /// <summary>The stage's work is landing: the merge queue is testing or merging it.</summary>
        LandingInProgress,
        /// <summary>The stage's work could not land.</summary>
        LandingFailed,
        /// <summary>The stage failed to launch and waits out its backoff before the next attempt.</summary>
        BackingOff,
        /// <summary>The stage used its time budget: it was held for a person, or it keeps running past it.</summary>
        OverBudget,
        /// <summary>The stage is Blocked or misconfigured and needs a person to continue.</summary>
        PausedForPerson,
        /// <summary>The stage's captain stopped, stalled or disappeared; recovery relaunches or reroutes it.</summary>
        RecoveryPending,
        /// <summary>No captain can take the stage: none exists, none matches, or its login or endpoint is unavailable.</summary>
        NoEligibleCaptain,
        /// <summary>The voyage is open but no rule explains why.</summary>
        Unknown
    }
}
