from ..enums import OpenStrEnum


class PostAuditAgentsEnumerateDecision(OpenStrEnum):
    ALLOWED = "Allowed"
    NEEDSAPPROVAL = "NeedsApproval"
    REFUSED = "Refused"
