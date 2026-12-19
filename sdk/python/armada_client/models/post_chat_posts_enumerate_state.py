from ..enums import OpenStrEnum


class PostChatPostsEnumerateState(OpenStrEnum):
    SENDING = "Sending"
    SENT = "Sent"
    UNDELIVERED = "Undelivered"
    WAITING = "Waiting"
