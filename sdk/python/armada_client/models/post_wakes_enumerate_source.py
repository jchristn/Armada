from ..enums import OpenStrEnum


class PostWakesEnumerateSource(OpenStrEnum):
    CHAT = "Chat"
    EVENT = "Event"
    GITHUB = "GitHub"
    MANUAL = "Manual"
    ONCE = "Once"
    SCHEDULE = "Schedule"
    WEBHOOK = "Webhook"
