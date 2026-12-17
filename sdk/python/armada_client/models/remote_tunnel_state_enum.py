from ..enums import OpenStrEnum


class RemoteTunnelStateEnum(OpenStrEnum):
    CONNECTED = "Connected"
    CONNECTING = "Connecting"
    DISABLED = "Disabled"
    DISCONNECTED = "Disconnected"
    ERROR = "Error"
    STOPPING = "Stopping"
