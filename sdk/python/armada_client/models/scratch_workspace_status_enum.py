from ..enums import OpenStrEnum


class ScratchWorkspaceStatusEnum(OpenStrEnum):
    CLEANED = "Cleaned"
    FAILED = "Failed"
    PENDING = "Pending"
    READY = "Ready"
