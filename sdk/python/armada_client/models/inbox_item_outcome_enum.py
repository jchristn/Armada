from ..enums import OpenStrEnum


class InboxItemOutcomeEnum(OpenStrEnum):
    ACKNOWLEDGED = "Acknowledged"
    ANSWERED = "Answered"
    CANCELLED = "Cancelled"
    EXPIRED = "Expired"
    FAILED = "Failed"
    FORWARDED = "Forwarded"
    INTERRUPTED = "Interrupted"
    SKIPPED = "Skipped"
