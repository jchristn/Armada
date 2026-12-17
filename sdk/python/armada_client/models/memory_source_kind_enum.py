from ..enums import OpenStrEnum


class MemorySourceKindEnum(OpenStrEnum):
    CONVERSATION = "Conversation"
    MANUAL = "Manual"
    MISSION = "Mission"
    OTHER = "Other"
    VESSEL = "Vessel"
    VOYAGE = "Voyage"
