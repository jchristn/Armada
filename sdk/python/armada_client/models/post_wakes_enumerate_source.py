from ..enums import OpenStrEnum


class PostWakesEnumerateSource(OpenStrEnum):
    EVENT = "Event"
    GITHUB = "GitHub"
    MANUAL = "Manual"
    ONCE = "Once"
    SCHEDULE = "Schedule"
    WEBHOOK = "Webhook"
