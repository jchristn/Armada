from ..enums import OpenStrEnum


class ObjectiveStatusEnum(OpenStrEnum):
    BLOCKED = "Blocked"
    CANCELLED = "Cancelled"
    COMPLETED = "Completed"
    DEPLOYED = "Deployed"
    DRAFT = "Draft"
    IN_PROGRESS = "InProgress"
    PLANNED = "Planned"
    RELEASED = "Released"
    SCOPED = "Scoped"
