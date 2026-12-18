from ..enums import OpenStrEnum


class AgentActDecisionEnum(OpenStrEnum):
    ALLOWED = "Allowed"
    NEEDS_APPROVAL = "NeedsApproval"
    REFUSED = "Refused"
