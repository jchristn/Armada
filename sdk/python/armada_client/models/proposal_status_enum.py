from ..enums import OpenStrEnum


class ProposalStatusEnum(OpenStrEnum):
    APPROVED = "Approved"
    EXECUTED = "Executed"
    EXPIRED = "Expired"
    FAILED = "Failed"
    PENDING = "Pending"
    REJECTED = "Rejected"
    STALE = "Stale"
