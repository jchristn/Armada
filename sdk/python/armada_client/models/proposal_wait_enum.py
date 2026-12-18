from ..enums import OpenStrEnum


class ProposalWaitEnum(OpenStrEnum):
    WAITING_FOR_APPROVAL = "WaitingForApproval"
    WAITING_FOR_APPROVER = "WaitingForApprover"
