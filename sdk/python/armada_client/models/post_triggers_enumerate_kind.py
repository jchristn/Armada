from ..enums import OpenStrEnum


class PostTriggersEnumerateKind(OpenStrEnum):
    EVENT = "Event"
    GITHUB = "GitHub"
    WEBHOOK = "Webhook"
