from ..enums import OpenStrEnum


class BlackBoxResolutionEnum(OpenStrEnum):
    ARMADA_FIXED = "ArmadaFixed"
    DUPLICATE = "Duplicate"
    OPEN = "Open"
    RESOLVED = "Resolved"
    UNKNOWN = "Unknown"
    WONT_FIX = "WontFix"
