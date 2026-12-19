from ..enums import OpenStrEnum


class GuardActionEnum(OpenStrEnum):
    CLOSE_THREAD = "CloseThread"
    ESCALATE = "Escalate"
    FREEZE_LINEAGE = "FreezeLineage"
    FREEZE_ORGANIZATION = "FreezeOrganization"
    FREEZE_SCOPE = "FreezeScope"
    FREEZE_THREAD = "FreezeThread"
    REFUSE = "Refuse"
    REQUEST_APPROVAL = "RequestApproval"
    RETURN_OPEN = "ReturnOpen"
    SKIP = "Skip"
    STOP = "Stop"
    WARN = "Warn"
