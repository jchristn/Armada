from ..enums import OpenStrEnum


class OutwardPostStateEnum(OpenStrEnum):
    FAILED = "Failed"
    POSTED = "Posted"
    SENDING = "Sending"
    UNCONFIRMED = "Unconfirmed"
