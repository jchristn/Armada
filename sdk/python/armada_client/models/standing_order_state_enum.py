from ..enums import OpenStrEnum


class StandingOrderStateEnum(OpenStrEnum):
    ACTIVE = "Active"
    DRAFT = "Draft"
    FROZEN = "Frozen"
    PAUSED = "Paused"
