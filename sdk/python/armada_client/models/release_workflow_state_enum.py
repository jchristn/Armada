from ..enums import OpenStrEnum


class ReleaseWorkflowStateEnum(OpenStrEnum):
    CLAIMED = "Claimed"
    FAILED = "Failed"
    RUNNING = "Running"
    STARTED = "Started"
    SUCCEEDED = "Succeeded"
