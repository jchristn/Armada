from ..enums import OpenStrEnum


class VoyageStatusEnum(OpenStrEnum):
    BUILDING = "Building"
    CANCELLED = "Cancelled"
    COMPLETE = "Complete"
    FAILED = "Failed"
    IN_PROGRESS = "InProgress"
    OPEN = "Open"
