from ..enums import OpenStrEnum


class TriggerKindEnum(OpenStrEnum):
    EVENT = "Event"
    GIT_HUB = "GitHub"
    WEBHOOK = "Webhook"
