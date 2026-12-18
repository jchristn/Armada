from ..enums import OpenStrEnum


class PostBacklogEnumerateStatus(OpenStrEnum):
    BLOCKED = "Blocked"
    CANCELLED = "Cancelled"
    COMPLETED = "Completed"
    DEPLOYED = "Deployed"
    DRAFT = "Draft"
    INPROGRESS = "InProgress"
    PLANNED = "Planned"
    RELEASED = "Released"
    SCOPED = "Scoped"
