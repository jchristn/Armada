from ..enums import OpenStrEnum


class RegistryVersionStateEnum(OpenStrEnum):
    ABSENT = "Absent"
    NEEDS_CREDENTIAL = "NeedsCredential"
    PRESENT = "Present"
    UNREACHABLE = "Unreachable"
    WITHDRAWN = "Withdrawn"
