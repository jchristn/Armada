from ..enums import OpenStrEnum


class BatteryTaskOutcomeEnum(OpenStrEnum):
    COULD_NOT_RUN = "CouldNotRun"
    FAILED = "Failed"
    PASSED = "Passed"
    PENDING_EVALUATION = "PendingEvaluation"
