from ..enums import OpenStrEnum


class HarborJobOutcomeEnum(OpenStrEnum):
    FAILED = "Failed"
    LOST = "Lost"
    RUNNING = "Running"
    STOPPED = "Stopped"
    SUCCEEDED = "Succeeded"
