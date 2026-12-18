from ..enums import OpenStrEnum


class PostHireRequestsEnumerateStatus(OpenStrEnum):
    APPROVED = "Approved"
    EXECUTED = "Executed"
    EXPIRED = "Expired"
    FAILED = "Failed"
    PENDING = "Pending"
    REJECTED = "Rejected"
    STALE = "Stale"
