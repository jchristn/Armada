from ..enums import OpenStrEnum


class ReleaseStatusEnum(OpenStrEnum):
    CANDIDATE = "Candidate"
    DRAFT = "Draft"
    FAILED = "Failed"
    NOTHING_TO_RELEASE = "NothingToRelease"
    ROLLED_BACK = "RolledBack"
    SHIPPED = "Shipped"
