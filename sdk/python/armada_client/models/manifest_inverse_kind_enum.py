from ..enums import OpenStrEnum


class ManifestInverseKindEnum(OpenStrEnum):
    DISCONNECT = "Disconnect"
    MOVE = "Move"
    NONE = "None"
    PAUSE_STANDING_ORDER = "PauseStandingOrder"
    RESTORE = "Restore"
    RESTORE_CARD = "RestoreCard"
    RESTORE_ENVELOPE = "RestoreEnvelope"
    RESTORE_SKILLS = "RestoreSkills"
    RESTORE_STANDING_ORDER = "RestoreStandingOrder"
    RESTORE_TEMPLATE = "RestoreTemplate"
    RETIRE = "Retire"
    REVOKE = "Revoke"
    ROLLBACK = "Rollback"
