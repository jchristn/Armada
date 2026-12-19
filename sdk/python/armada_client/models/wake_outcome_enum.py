from ..enums import OpenStrEnum


class WakeOutcomeEnum(OpenStrEnum):
    ACTED = "Acted"
    ATTENTION = "Attention"
    ESCALATED = "Escalated"
    FAILED = "Failed"
    QUIET = "Quiet"
    SKIPPED = "Skipped"
    UNREPORTED = "Unreported"
