from ..enums import OpenStrEnum


class FindingDispositionEnum(OpenStrEnum):
    DEFERRED = "Deferred"
    DUPLICATE = "Duplicate"
    FIXED = "Fixed"
    REJECTED = "Rejected"
