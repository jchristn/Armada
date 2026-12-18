from ..enums import OpenStrEnum


class PostReleasesEnumerateStatus(OpenStrEnum):
    CANDIDATE = "Candidate"
    DRAFT = "Draft"
    FAILED = "Failed"
    ROLLEDBACK = "RolledBack"
    SHIPPED = "Shipped"
