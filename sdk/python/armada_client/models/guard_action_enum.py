from ..enums import OpenStrEnum


class GuardActionEnum(OpenStrEnum):
    FREEZE_LINEAGE = "FreezeLineage"
    FREEZE_ORGANIZATION = "FreezeOrganization"
    REFUSE = "Refuse"
    REQUEST_APPROVAL = "RequestApproval"
