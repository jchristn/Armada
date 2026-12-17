from ..enums import OpenStrEnum


class PlanningSessionStatusEnum(OpenStrEnum):
    ACTIVE = "Active"
    CREATED = "Created"
    FAILED = "Failed"
    RESPONDING = "Responding"
    STOPPED = "Stopped"
    STOPPING = "Stopping"
