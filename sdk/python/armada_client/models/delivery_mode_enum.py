from ..enums import OpenStrEnum


class DeliveryModeEnum(OpenStrEnum):
    HELD_FOR_BRIEF = "HeldForBrief"
    IN_APP_ONLY = "InAppOnly"
    PUSH_NOW = "PushNow"
