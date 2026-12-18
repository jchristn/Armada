from ..enums import OpenStrEnum


class PostDeploymentsEnumerateVerificationStatus(OpenStrEnum):
    FAILED = "Failed"
    NOTRUN = "NotRun"
    PARTIAL = "Partial"
    PASSED = "Passed"
    RUNNING = "Running"
    SKIPPED = "Skipped"
