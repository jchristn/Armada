from ..enums import OpenStrEnum


class PostCheckRunsEnumerateStatus(OpenStrEnum):
    CANCELED = "Canceled"
    FAILED = "Failed"
    PASSED = "Passed"
    PENDING = "Pending"
    RUNNING = "Running"
