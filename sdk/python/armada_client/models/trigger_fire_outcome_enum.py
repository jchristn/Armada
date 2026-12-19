from ..enums import OpenStrEnum


class TriggerFireOutcomeEnum(OpenStrEnum):
    ACCEPTED = "Accepted"
    BAD_SIGNATURE = "BadSignature"
    DISABLED = "Disabled"
    IGNORED = "Ignored"
    RATE_LIMITED = "RateLimited"
    REPLAYED = "Replayed"
    TOO_LARGE = "TooLarge"
