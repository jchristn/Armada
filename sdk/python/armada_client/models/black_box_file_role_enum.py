from ..enums import OpenStrEnum


class BlackBoxFileRoleEnum(OpenStrEnum):
    BOUNDARY_VIOLATION = "BoundaryViolation"
    CHANGED_BY_CONFLICTING_MISSION = "ChangedByConflictingMission"
    CHANGED_BY_MISSION = "ChangedByMission"
    CONFLICTED = "Conflicted"
    DIRTY_IN_CHECKOUT = "DirtyInCheckout"
    OUT_OF_SCOPE = "OutOfScope"
    UNKNOWN = "Unknown"
