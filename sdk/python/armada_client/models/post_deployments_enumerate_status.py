from ..enums import OpenStrEnum


class PostDeploymentsEnumerateStatus(OpenStrEnum):
    DENIED = "Denied"
    FAILED = "Failed"
    PENDINGAPPROVAL = "PendingApproval"
    ROLLEDBACK = "RolledBack"
    ROLLINGBACK = "RollingBack"
    RUNNING = "Running"
    SUCCEEDED = "Succeeded"
    VERIFICATIONFAILED = "VerificationFailed"
