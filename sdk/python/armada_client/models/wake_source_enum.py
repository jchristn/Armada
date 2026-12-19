from ..enums import OpenStrEnum


class WakeSourceEnum(OpenStrEnum):
    EVENT = "Event"
    GIT_HUB = "GitHub"
    MANUAL = "Manual"
    ONCE = "Once"
    SCHEDULE = "Schedule"
    WEBHOOK = "Webhook"
