from ..enums import OpenStrEnum


class PostAuditAgentsEnumerateResult(OpenStrEnum):
    FAILED = "Failed"
    NOTPERFORMED = "NotPerformed"
    STARTED = "Started"
    SUCCEEDED = "Succeeded"
