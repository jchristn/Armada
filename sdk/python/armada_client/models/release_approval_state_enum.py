from ..enums import OpenStrEnum


class ReleaseApprovalStateEnum(OpenStrEnum):
    APPROVED = "Approved"
    CLOSED = "Closed"
    OPEN = "Open"
    REJECTED = "Rejected"
    STALE = "Stale"
