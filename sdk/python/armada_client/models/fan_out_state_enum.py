from ..enums import OpenStrEnum


class FanOutStateEnum(OpenStrEnum):
    FAILED = "Failed"
    MET = "Met"
    OPEN = "Open"
    TIMED_OUT = "TimedOut"
