from ..enums import OpenStrEnum


class FleetActionRunStatusEnum(OpenStrEnum):
    CANCELLED = "Cancelled"
    COMPLETED = "Completed"
    COMPLETED_WITH_FAILURES = "CompletedWithFailures"
    FAILED = "Failed"
    PENDING = "Pending"
    RUNNING = "Running"
