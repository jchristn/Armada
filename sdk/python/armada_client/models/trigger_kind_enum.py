from ..enums import OpenStrEnum


class TriggerKindEnum(OpenStrEnum):
    CHAT = "Chat"
    EVENT = "Event"
    GIT_HUB = "GitHub"
    WEBHOOK = "Webhook"
