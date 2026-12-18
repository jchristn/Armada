from ..enums import OpenStrEnum


class GetUsageSnapshotsStatus(OpenStrEnum):
    AUTHMISSING = "AuthMissing"
    ESTIMATED = "Estimated"
    FAILED = "Failed"
    OK = "Ok"
    UNSUPPORTED = "Unsupported"
