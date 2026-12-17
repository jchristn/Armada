from ..enums import OpenStrEnum


class BlackBoxJobStateEnum(OpenStrEnum):
    CANCELLED = "Cancelled"
    COMPLETED = "Completed"
    FAILED = "Failed"
    PENDING = "Pending"
    RUNNING = "Running"
    UNKNOWN = "Unknown"
