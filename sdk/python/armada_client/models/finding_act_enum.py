from ..enums import OpenStrEnum


class FindingActEnum(OpenStrEnum):
    AMENDMENT_REFUSED = "AmendmentRefused"
    AMENDMENT_STARTED = "AmendmentStarted"
    DECIDED = "Decided"
    DISPOSED = "Disposed"
    ESCALATED = "Escalated"
    FILED = "Filed"
    REOPENED = "Reopened"
    VERIFIED = "Verified"
