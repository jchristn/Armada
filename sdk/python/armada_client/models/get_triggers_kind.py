from ..enums import OpenStrEnum


class GetTriggersKind(OpenStrEnum):
    CHAT = "Chat"
    EVENT = "Event"
    GITHUB = "GitHub"
    WEBHOOK = "Webhook"
