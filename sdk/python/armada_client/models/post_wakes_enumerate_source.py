from ..enums import OpenStrEnum


class PostWakesEnumerateSource(OpenStrEnum):
    EVENT = "Event"
    GITHUB = "GitHub"
    MANUAL = "Manual"
    SCHEDULE = "Schedule"
    WEBHOOK = "Webhook"
