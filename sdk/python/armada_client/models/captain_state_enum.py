from ..enums import OpenStrEnum


class CaptainStateEnum(OpenStrEnum):
    ANALYZING = "Analyzing"
    IDLE = "Idle"
    PLANNING = "Planning"
    QUARANTINED = "Quarantined"
    REFINING = "Refining"
    STALLED = "Stalled"
    STOPPING = "Stopping"
    WORKING = "Working"
