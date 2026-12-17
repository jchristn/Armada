from ..enums import OpenStrEnum


class RunbookExecutionStatusEnum(OpenStrEnum):
    CANCELLED = "Cancelled"
    COMPLETED = "Completed"
    RUNNING = "Running"
