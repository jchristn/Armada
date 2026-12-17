from ..enums import OpenStrEnum


class TenantExportStatusEnum(OpenStrEnum):
    COMPLETED = "Completed"
    EXPIRED = "Expired"
    FAILED = "Failed"
    PENDING = "Pending"
    RUNNING = "Running"
