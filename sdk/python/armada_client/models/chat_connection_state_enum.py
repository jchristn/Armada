from ..enums import OpenStrEnum


class ChatConnectionStateEnum(OpenStrEnum):
    CONNECTED = "Connected"
    CONNECTING = "Connecting"
    FAILED = "Failed"
    OFF = "Off"
