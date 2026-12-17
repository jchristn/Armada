from ..enums import OpenStrEnum


class ModelAlertActionEnum(OpenStrEnum):
    APPLY_TIER = "ApplyTier"
    COMPACT_TEMPLATE = "CompactTemplate"
    IGNORE = "Ignore"
    MOVE_DOWN = "MoveDown"
    REEVALUATE = "Reevaluate"
    REMOVE_FROM_EMPLOYEE = "RemoveFromEmployee"
