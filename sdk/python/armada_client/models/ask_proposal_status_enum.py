from ..enums import OpenStrEnum


class AskProposalStatusEnum(OpenStrEnum):
    APPROVED = "Approved"
    EXECUTED = "Executed"
    EXPIRED = "Expired"
    FAILED = "Failed"
    PENDING = "Pending"
    REJECTED = "Rejected"
