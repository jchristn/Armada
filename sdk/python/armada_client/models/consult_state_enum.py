from ..enums import OpenStrEnum


class ConsultStateEnum(OpenStrEnum):
    ANSWERED = "Answered"
    CANCELLED = "Cancelled"
    FAILED = "Failed"
    QUEUED = "Queued"
    RUNNING = "Running"
    UNANSWERED = "Unanswered"
