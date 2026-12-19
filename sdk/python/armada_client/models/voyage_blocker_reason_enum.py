from ..enums import OpenStrEnum


class VoyageBlockerReasonEnum(OpenStrEnum):
    AWAITING_AMENDMENT = "AwaitingAmendment"
    AWAITING_ANSWER = "AwaitingAnswer"
    AWAITING_LANDING = "AwaitingLanding"
    BACKING_OFF = "BackingOff"
    FROZEN = "Frozen"
    HELD_FOR_REVIEW = "HeldForReview"
    LANDING_FAILED = "LandingFailed"
    LANDING_IN_PROGRESS = "LandingInProgress"
    NO_ELIGIBLE_CAPTAIN = "NoEligibleCaptain"
    OVER_BUDGET = "OverBudget"
    PAUSED_FOR_PERSON = "PausedForPerson"
    RECOVERY_PENDING = "RecoveryPending"
    UNKNOWN = "Unknown"
    WAITING_FOR_APPROVAL = "WaitingForApproval"
    WAITING_FOR_CAPACITY = "WaitingForCapacity"
    WAITING_ON_DEPENDENCY = "WaitingOnDependency"
