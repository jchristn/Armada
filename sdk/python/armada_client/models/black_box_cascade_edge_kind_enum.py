from ..enums import OpenStrEnum


class BlackBoxCascadeEdgeKindEnum(OpenStrEnum):
    BLOCKED_BY = "BlockedBy"
    CANCELLED_BECAUSE = "CancelledBecause"
    DEPENDS_ON = "DependsOn"
    SIBLING = "Sibling"
    UNKNOWN = "Unknown"
