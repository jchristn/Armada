from ..enums import OpenStrEnum


class PostTriggersByIdFiresEnumerateOutcome(OpenStrEnum):
    ACCEPTED = "Accepted"
    BADSIGNATURE = "BadSignature"
    DISABLED = "Disabled"
    IGNORED = "Ignored"
    RATELIMITED = "RateLimited"
    REPLAYED = "Replayed"
    TOOLARGE = "TooLarge"
