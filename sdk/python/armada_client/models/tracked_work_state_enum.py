from ..enums import OpenStrEnum


class TrackedWorkStateEnum(OpenStrEnum):
    ACTIVE = "Active"
    CANCELLED = "Cancelled"
    FAILED = "Failed"
    SUCCEEDED = "Succeeded"
