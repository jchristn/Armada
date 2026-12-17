from ..enums import OpenStrEnum


class CheckRunStatusEnum(OpenStrEnum):
    CANCELED = "Canceled"
    FAILED = "Failed"
    PASSED = "Passed"
    PENDING = "Pending"
    RUNNING = "Running"
