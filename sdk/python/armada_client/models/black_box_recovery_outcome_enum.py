from ..enums import OpenStrEnum


class BlackBoxRecoveryOutcomeEnum(OpenStrEnum):
    EXPIRED = "Expired"
    FAILED = "Failed"
    PENDING = "Pending"
    RUN_FAILED = "RunFailed"
    SUCCEEDED = "Succeeded"
    UNKNOWN = "Unknown"
