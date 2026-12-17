from ..enums import OpenStrEnum


class CliPermissionRequestStatusEnum(OpenStrEnum):
    ALLOWED = "Allowed"
    CANCELLED = "Cancelled"
    DENIED = "Denied"
    EXPIRED = "Expired"
    PENDING = "Pending"
