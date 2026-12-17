from ..enums import OpenStrEnum


class DeploymentStatusEnum(OpenStrEnum):
    DENIED = "Denied"
    FAILED = "Failed"
    PENDING_APPROVAL = "PendingApproval"
    ROLLED_BACK = "RolledBack"
    ROLLING_BACK = "RollingBack"
    RUNNING = "Running"
    SUCCEEDED = "Succeeded"
    VERIFICATION_FAILED = "VerificationFailed"
