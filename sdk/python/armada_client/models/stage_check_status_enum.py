from ..enums import OpenStrEnum


class StageCheckStatusEnum(OpenStrEnum):
    COULD_NOT_RUN = "CouldNotRun"
    FAILED = "Failed"
    PASSED = "Passed"
    SKIPPED = "Skipped"
