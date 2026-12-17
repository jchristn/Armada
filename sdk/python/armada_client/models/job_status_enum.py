from ..enums import OpenStrEnum


class JobStatusEnum(OpenStrEnum):
    CANCELLED = "Cancelled"
    FAILED = "Failed"
    QUEUED = "Queued"
    RUNNING = "Running"
    SUCCEEDED = "Succeeded"
