from ..enums import OpenStrEnum


class DirectoryReachEnum(OpenStrEnum):
    DIRECT = "Direct"
    SELF = "Self"
    THROUGH_MANAGER = "ThroughManager"
    UNREACHABLE = "Unreachable"
