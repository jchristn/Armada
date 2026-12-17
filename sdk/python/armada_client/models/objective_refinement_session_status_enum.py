from ..enums import OpenStrEnum


class ObjectiveRefinementSessionStatusEnum(OpenStrEnum):
    ACTIVE = "Active"
    COMPLETED = "Completed"
    CREATED = "Created"
    FAILED = "Failed"
    RESPONDING = "Responding"
    STOPPED = "Stopped"
    STOPPING = "Stopping"
