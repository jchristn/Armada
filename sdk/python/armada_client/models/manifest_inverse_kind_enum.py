from ..enums import OpenStrEnum


class ManifestInverseKindEnum(OpenStrEnum):
    DISCONNECT = "Disconnect"
    MOVE = "Move"
    NONE = "None"
    RESTORE = "Restore"
    RESTORE_CARD = "RestoreCard"
    RESTORE_SKILLS = "RestoreSkills"
    RESTORE_TEMPLATE = "RestoreTemplate"
    RETIRE = "Retire"
    REVOKE = "Revoke"
    ROLLBACK = "Rollback"
