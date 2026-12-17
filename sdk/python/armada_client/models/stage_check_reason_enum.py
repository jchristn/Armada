from ..enums import OpenStrEnum


class StageCheckReasonEnum(OpenStrEnum):
    ERROR = "Error"
    HARBOR_DISCONNECTED = "HarborDisconnected"
    NONE = "None"
    NO_COMMANDS = "NoCommands"
    NO_DOCK = "NoDock"
    NO_NEW_COMMIT = "NoNewCommit"
    NO_WORKFLOW_PROFILE = "NoWorkflowProfile"
    REVIEW_EMPLOYEE = "ReviewEmployee"
    RUNTIME_NOT_CHECKED = "RuntimeNotChecked"
    TIMED_OUT = "TimedOut"
    VERIFIER_REPORTED_BLOCKER = "VerifierReportedBlocker"
