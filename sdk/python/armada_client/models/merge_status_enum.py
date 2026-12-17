from ..enums import OpenStrEnum


class MergeStatusEnum(OpenStrEnum):
    CANCELLED = "Cancelled"
    FAILED = "Failed"
    LANDED = "Landed"
    PASSED = "Passed"
    QUEUED = "Queued"
    TESTING = "Testing"
