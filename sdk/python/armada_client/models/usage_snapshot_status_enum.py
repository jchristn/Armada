from ..enums import OpenStrEnum


class UsageSnapshotStatusEnum(OpenStrEnum):
    AUTH_MISSING = "AuthMissing"
    ESTIMATED = "Estimated"
    FAILED = "Failed"
    OK = "Ok"
    UNSUPPORTED = "Unsupported"
