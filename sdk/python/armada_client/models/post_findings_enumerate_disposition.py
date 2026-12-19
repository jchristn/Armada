from ..enums import OpenStrEnum


class PostFindingsEnumerateDisposition(OpenStrEnum):
    DEFERRED = "Deferred"
    DUPLICATE = "Duplicate"
    FIXED = "Fixed"
    REJECTED = "Rejected"
