from ..enums import OpenStrEnum


class GetUsageMissionsStatus(OpenStrEnum):
    AUTHMISSING = "AuthMissing"
    ESTIMATED = "Estimated"
    FAILED = "Failed"
    OK = "Ok"
    UNSUPPORTED = "Unsupported"
