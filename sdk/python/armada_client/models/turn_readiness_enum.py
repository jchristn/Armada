from ..enums import OpenStrEnum


class TurnReadinessEnum(OpenStrEnum):
    BUSY = "Busy"
    NO_CAPTAIN = "NoCaptain"
    PAUSED = "Paused"
    READY = "Ready"
    SIGNED_OUT = "SignedOut"
