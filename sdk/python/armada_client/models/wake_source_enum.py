from ..enums import OpenStrEnum


class WakeSourceEnum(OpenStrEnum):
    EVENT = "Event"
    GIT_HUB = "GitHub"
    MANUAL = "Manual"
    SCHEDULE = "Schedule"
    WEBHOOK = "Webhook"
