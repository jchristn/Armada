from ..enums import OpenStrEnum


class PublishIntentStateEnum(OpenStrEnum):
    ABANDONED = "Abandoned"
    BURNED = "Burned"
    CONFIRMED = "Confirmed"
    INTENT = "Intent"
    PARTIAL = "Partial"
    PUSHED = "Pushed"
