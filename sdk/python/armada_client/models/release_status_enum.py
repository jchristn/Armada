from ..enums import OpenStrEnum


class ReleaseStatusEnum(OpenStrEnum):
    CANDIDATE = "Candidate"
    DRAFT = "Draft"
    FAILED = "Failed"
    ROLLED_BACK = "RolledBack"
    SHIPPED = "Shipped"
