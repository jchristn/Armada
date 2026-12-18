from ..enums import OpenStrEnum


class GetUsageLatestStatus(OpenStrEnum):
    AUTHMISSING = "AuthMissing"
    ESTIMATED = "Estimated"
    FAILED = "Failed"
    OK = "Ok"
    UNSUPPORTED = "Unsupported"
