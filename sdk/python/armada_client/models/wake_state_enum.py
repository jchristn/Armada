from ..enums import OpenStrEnum


class WakeStateEnum(OpenStrEnum):
    CLAIMED = "Claimed"
    ENDED = "Ended"
    RUNNING = "Running"
    WAITING = "Waiting"
