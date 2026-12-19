from ..enums import OpenStrEnum


class ReleaseApprovalLineKindEnum(OpenStrEnum):
    ALTERNATIVE = "Alternative"
    BREAKING = "Breaking"
    FEATURE = "Feature"
    FILE = "File"
    FIX = "Fix"
    NOTE = "Note"
    OTHER = "Other"
    PACKAGE = "Package"
