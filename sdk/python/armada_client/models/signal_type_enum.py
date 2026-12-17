from ..enums import OpenStrEnum


class SignalTypeEnum(OpenStrEnum):
    ASSIGNMENT = "Assignment"
    COMPLETION = "Completion"
    ERROR = "Error"
    HEARTBEAT = "Heartbeat"
    MAIL = "Mail"
    NUDGE = "Nudge"
    PROGRESS = "Progress"
