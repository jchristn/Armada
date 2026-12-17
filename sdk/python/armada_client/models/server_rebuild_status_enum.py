from ..enums import OpenStrEnum


class ServerRebuildStatusEnum(OpenStrEnum):
    BUILDING = "Building"
    CUTTING_OVER = "CuttingOver"
    FAILED = "Failed"
    ROLLED_BACK = "RolledBack"
    SUCCEEDED = "Succeeded"
