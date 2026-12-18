from ..enums import OpenStrEnum


class CaptainStateEnum(OpenStrEnum):
    ANALYZING = "Analyzing"
    IDLE = "Idle"
    QUARANTINED = "Quarantined"
    STALLED = "Stalled"
    STOPPING = "Stopping"
    WORKING = "Working"
