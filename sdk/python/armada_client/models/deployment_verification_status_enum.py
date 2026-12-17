from ..enums import OpenStrEnum


class DeploymentVerificationStatusEnum(OpenStrEnum):
    FAILED = "Failed"
    NOT_RUN = "NotRun"
    PARTIAL = "Partial"
    PASSED = "Passed"
    RUNNING = "Running"
    SKIPPED = "Skipped"
