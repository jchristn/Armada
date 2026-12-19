from ..enums import OpenStrEnum


class ChatPostStateEnum(OpenStrEnum):
    SENDING = "Sending"
    SENT = "Sent"
    UNDELIVERED = "Undelivered"
    WAITING = "Waiting"
