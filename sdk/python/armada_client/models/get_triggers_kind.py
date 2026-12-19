from ..enums import OpenStrEnum


class GetTriggersKind(OpenStrEnum):
    EVENT = "Event"
    GITHUB = "GitHub"
    WEBHOOK = "Webhook"
