from ..enums import OpenStrEnum


class PostWakesEnumerateOutcome(OpenStrEnum):
    ACTED = "Acted"
    ATTENTION = "Attention"
    ESCALATED = "Escalated"
    FAILED = "Failed"
    QUIET = "Quiet"
    SKIPPED = "Skipped"
    UNREPORTED = "Unreported"
