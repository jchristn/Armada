from ..enums import OpenStrEnum


class PostObjectivesEnumerateStatus(OpenStrEnum):
    BLOCKED = "Blocked"
    CANCELLED = "Cancelled"
    COMPLETED = "Completed"
    DEPLOYED = "Deployed"
    DRAFT = "Draft"
    INPROGRESS = "InProgress"
    PLANNED = "Planned"
    RELEASED = "Released"
    SCOPED = "Scoped"
