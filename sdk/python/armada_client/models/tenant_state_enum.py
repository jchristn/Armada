from ..enums import OpenStrEnum


class TenantStateEnum(OpenStrEnum):
    ACTIVE = "Active"
    PENDING_DELETION = "PendingDeletion"
    SUSPENDED = "Suspended"
