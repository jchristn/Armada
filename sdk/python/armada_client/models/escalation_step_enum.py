from ..enums import OpenStrEnum


class EscalationStepEnum(OpenStrEnum):
    ANSWERED = "Answered"
    CANCELLED = "Cancelled"
    PASSED_UP = "PassedUp"
    RAISED = "Raised"
    RAISED_AGAIN = "RaisedAgain"
    SKIPPED_LEVEL = "SkippedLevel"
    TIMED_OUT = "TimedOut"
