from ..enums import OpenStrEnum


class PostTriggersEnumerateKind(OpenStrEnum):
    CHAT = "Chat"
    EVENT = "Event"
    GITHUB = "GitHub"
    WEBHOOK = "Webhook"
