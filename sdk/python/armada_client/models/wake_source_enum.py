from ..enums import OpenStrEnum


class WakeSourceEnum(OpenStrEnum):
    CHAT = "Chat"
    EVENT = "Event"
    GIT_HUB = "GitHub"
    MANUAL = "Manual"
    ONCE = "Once"
    SCHEDULE = "Schedule"
    WEBHOOK = "Webhook"
