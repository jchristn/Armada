from ..enums import OpenStrEnum


class PostReleasesEnumerateStatus(OpenStrEnum):
    CANDIDATE = "Candidate"
    DRAFT = "Draft"
    FAILED = "Failed"
    NOTHINGTORELEASE = "NothingToRelease"
    ROLLEDBACK = "RolledBack"
    SHIPPED = "Shipped"
