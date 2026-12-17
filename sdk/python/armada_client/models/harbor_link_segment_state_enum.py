from ..enums import OpenStrEnum


class HarborLinkSegmentStateEnum(OpenStrEnum):
    CONNECTED = "Connected"
    DOWN = "Down"
    RECONNECTING = "Reconnecting"
    UNKNOWN = "Unknown"
