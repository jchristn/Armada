from ..enums import OpenStrEnum


class ReleaseRunStateEnum(OpenStrEnum):
    CANCELLED = "Cancelled"
    COMPLETED = "Completed"
    FAILED = "Failed"
    RUNNING = "Running"
    WAITING_FOR_PERSON = "WaitingForPerson"
