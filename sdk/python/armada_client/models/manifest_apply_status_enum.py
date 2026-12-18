from ..enums import OpenStrEnum


class ManifestApplyStatusEnum(OpenStrEnum):
    APPLIED = "Applied"
    PARTLY_APPLIED = "PartlyApplied"
    PARTLY_REVERTED = "PartlyReverted"
    REVERTED = "Reverted"
