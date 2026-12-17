from ..enums import OpenStrEnum


class HarborConnectionStatusEnum(OpenStrEnum):
    CONNECTED = "Connected"
    DEGRADED = "Degraded"
    DISCONNECTED = "Disconnected"
    UNKNOWN = "Unknown"
