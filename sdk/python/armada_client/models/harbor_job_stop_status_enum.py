from ..enums import OpenStrEnum


class HarborJobStopStatusEnum(OpenStrEnum):
    ALREADY_ENDED = "AlreadyEnded"
    HARBOR_NOT_CONNECTED = "HarborNotConnected"
    NOT_FOUND = "NotFound"
    REQUESTED = "Requested"
