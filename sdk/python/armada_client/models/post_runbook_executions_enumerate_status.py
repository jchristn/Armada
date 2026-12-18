from ..enums import OpenStrEnum


class PostRunbookExecutionsEnumerateStatus(OpenStrEnum):
    CANCELLED = "Cancelled"
    COMPLETED = "Completed"
    RUNNING = "Running"
