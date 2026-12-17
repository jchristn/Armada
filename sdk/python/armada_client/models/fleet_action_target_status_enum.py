from ..enums import OpenStrEnum


class FleetActionTargetStatusEnum(OpenStrEnum):
    CANCELLED = "Cancelled"
    FAILED = "Failed"
    FINDINGS = "Findings"
    PENDING = "Pending"
    RUNNING = "Running"
    SKIPPED = "Skipped"
    SUCCEEDED = "Succeeded"
    TIMED_OUT = "TimedOut"
