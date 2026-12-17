from ..enums import OpenStrEnum


class AskTrackedWorkStateEnum(OpenStrEnum):
    ACTIVE = "Active"
    CANCELLED = "Cancelled"
    FAILED = "Failed"
    SUCCEEDED = "Succeeded"
