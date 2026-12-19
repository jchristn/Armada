from ..enums import OpenStrEnum


class PushCategoryEnum(OpenStrEnum):
    BRIEF = "Brief"
    CAPTAIN_STALLED = "CaptainStalled"
    CLI_PERMISSION = "CliPermission"
    DEPLOYMENT_APPROVAL = "DeploymentApproval"
    LANDING_FAILED = "LandingFailed"
    MISSION_FAILED = "MissionFailed"
    MISSION_REVIEW = "MissionReview"
    MISSION_TIERED_UP = "MissionTieredUp"
    MODEL_ALERT = "ModelAlert"
    PROPOSAL = "Proposal"
    RECOVERY_EXHAUSTED = "RecoveryExhausted"
    RUNTIME_LOGIN = "RuntimeLogin"
    VOYAGE_FINISHED = "VoyageFinished"
    WAKE_ATTENTION = "WakeAttention"
