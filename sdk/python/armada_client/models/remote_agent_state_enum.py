from ..enums import OpenStrEnum


class RemoteAgentStateEnum(OpenStrEnum):
    AVAILABLE = "Available"
    CARD_CHANGED = "CardChanged"
    DRAFT = "Draft"
    UNAVAILABLE = "Unavailable"
